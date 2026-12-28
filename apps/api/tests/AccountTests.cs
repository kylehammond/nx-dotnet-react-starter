using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Features.Auth;
using Api.Features.Weather;
using Connectors.Postgres;
using Connectors.Postgres.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Api.Tests;

public sealed class AccountTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Activity_shows_your_own_sign_ins_and_sign_outs_newest_first()
    {
        await factory.SignedInAsync(1);
        var me = await factory.SignedInAsync(2);
        await me.PostAsync("/api/auth/logout", null, Ct);
        me = await factory.SignedInAsync(2);
        await me.PostAsync("/api/auth/logout-everywhere", null, Ct);
        me = await factory.SignedInAsync(2);

        (await ActivityAsync(me)).ShouldBe(
            ["SignedIn", "SignedOutEverywhere", "SignedIn", "SignedOut", "SignedIn", "AccountCreated"]);
    }

    [Fact]
    public async Task Deleting_an_account_removes_everything_but_an_anonymous_record()
    {
        var (me, elsewhere, other) = (await factory.SignedInAsync(3), await factory.SignedInAsync(3), await factory.SignedInAsync(4));
        var id = Guid.Parse((await me.GetFromJsonAsync<MeResponse>("/api/auth/me", Ct))!.Id);
        var oslo = new SavePlaceRequest("Oslo", null, "Norway", 59.91, 10.75);
        await me.PostAsJsonAsync("/api/weather/places", oslo, Ct);
        await other.PostAsJsonAsync("/api/weather/places", oslo, Ct);

        (await me.DeleteAsync("/api/account", Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await me.GetAsync("/api/auth/me", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await elsewhere.GetAsync("/api/auth/me", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await other.GetFromJsonAsync<SavedPlaceResponse[]>("/api/weather/places", Ct))!.Length.ShouldBe(1);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.Users.AnyAsync(u => u.Id == id || u.GitHubId == 3, Ct)).ShouldBeFalse();
        (await db.Sessions.AnyAsync(s => s.UserId == id, Ct)).ShouldBeFalse();
        (await db.SavedPlaces.AnyAsync(p => p.UserId == id, Ct)).ShouldBeFalse();
        (await db.AuditEvents.Where(e => e.UserId == id).OrderBy(e => e.Id).Select(e => e.Action).LastAsync(Ct)).ShouldBe(AuditAction.AccountDeleted);

        // Coming back starts from nothing.
        (await ActivityAsync(await factory.SignedInAsync(3))).ShouldBe(["SignedIn", "AccountCreated"]);
    }

    [Theory]
    [InlineData("GET", "/api/account/activity")]
    [InlineData("DELETE", "/api/account")]
    public async Task Both_need_a_session(string method, string url)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        (await factory.CreateClient().SendAsync(request, Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static async Task<string?[]> ActivityAsync(HttpClient browser) =>
        [.. (await browser.GetFromJsonAsync<JsonElement>("/api/account/activity", Ct)).EnumerateArray().Select(e => e.GetProperty("action").GetString())];
}
