using System.Net;
using System.Net.Http.Json;
using Api.Features.Auth;
using Connectors.Postgres;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Api.Tests;

public sealed class AuthTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = NewBrowser(factory);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static HttpClient NewBrowser(ApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    /// <summary>Starts signing in and returns the query string the API sent to GitHub.</summary>
    private static async Task<Dictionary<string, string>> StartAsync(HttpClient browser)
    {
        var res = await browser.GetAsync("/api/auth/login", Ct);
        res.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        res.Headers.Location!.GetLeftPart(UriPartial.Path).ShouldBe("https://github.com/login/oauth/authorize");
        return QueryHelpers.ParseQuery(res.Headers.Location.Query).ToDictionary(q => q.Key, q => q.Value.ToString());
    }

    private async Task<HttpResponseMessage> LoginAsync(HttpClient browser, long gitHubId, string login)
    {
        (factory.GitHub.Id, factory.GitHub.Login) = (gitHubId, login);
        var state = Uri.EscapeDataString((await StartAsync(browser))["state"]);
        return await browser.GetAsync($"/api/auth/github/callback?code=abc&state={state}", Ct);
    }

    private static Task<MeResponse?> GetMeAsync(HttpClient browser) =>
        browser.GetFromJsonAsync<MeResponse>("/api/auth/me", Ct);

    [Fact]
    public async Task Health_is_ok() =>
        (await _client.GetAsync("/health", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

    [Fact]
    public async Task Login_asks_GitHub_to_return_to_the_public_callback_url() =>
        (await StartAsync(_client))["redirect_uri"].ShouldBe("http://localhost/api/auth/github/callback");

    [Fact]
    public async Task Signing_in_starts_a_session_that_scripts_cannot_read()
    {
        var res = await LoginAsync(_client, 100, "octocat");

        res.Headers.Location!.OriginalString.ShouldBe("/account");
        var cookie = res.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("session="));
        cookie.ShouldContain("httponly", Case.Insensitive);
        cookie.ShouldContain("samesite=lax", Case.Insensitive);
        (await GetMeAsync(_client))!.Login.ShouldBe("octocat");
    }

    [Fact]
    public async Task Signing_in_again_keeps_the_user_and_picks_up_a_renamed_login()
    {
        await LoginAsync(_client, 200, "before");
        var first = await GetMeAsync(_client);

        var other = NewBrowser(factory);
        await LoginAsync(other, 200, "after");
        var second = await GetMeAsync(other);

        second!.Id.ShouldBe(first!.Id);
        second.Login.ShouldBe("after");
    }

    [Fact]
    public async Task Cancelling_on_GitHub_returns_to_the_login_page()
    {
        var state = Uri.EscapeDataString((await StartAsync(_client))["state"]);
        var res = await _client.GetAsync($"/api/auth/github/callback?error=access_denied&state={state}", Ct);

        res.Headers.Location!.OriginalString.ShouldBe("/login?problem=cancelled");
        (await _client.GetAsync("/api/auth/me", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("/some/page?tab=1", "/some/page?tab=1")]
    [InlineData("https://evil.example.com", "/account")]
    [InlineData("//evil.example.com", "/account")]
    [InlineData("/\\evil.example.com", "/account")]
    public async Task Signing_in_continues_to_the_page_you_wanted_but_never_another_site(string next, string expected)
    {
        var start = await _client.GetAsync($"/api/auth/login?next={Uri.EscapeDataString(next)}", Ct);
        var state = QueryHelpers.ParseQuery(start.Headers.Location!.Query)["state"].ToString();
        var res = await _client.GetAsync($"/api/auth/github/callback?code=abc&state={Uri.EscapeDataString(state)}", Ct);

        res.Headers.Location!.OriginalString.ShouldBe(expected);
    }

    [Fact]
    public async Task A_callback_this_browser_did_not_start_is_rejected()
    {
        var state = Uri.EscapeDataString((await StartAsync(NewBrowser(factory)))["state"]);
        var res = await _client.GetAsync($"/api/auth/github/callback?code=abc&state={state}", Ct);

        res.Headers.Location!.OriginalString.ShouldBe("/login?problem=failed");
        (await _client.GetAsync("/api/auth/me", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        await LoginAsync(_client, 300, "octocat");
        (await _client.PostAsync("/api/auth/logout", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await _client.GetAsync("/api/auth/me", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_copied_cookie_stops_working_after_signing_out()
    {
        var copy = SessionCookie(await LoginAsync(_client, 400, "octocat"));
        (await GetMeWithAsync(copy)).ShouldBe(HttpStatusCode.OK);

        await _client.PostAsync("/api/auth/logout", null, Ct);

        (await GetMeWithAsync(copy)).ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Signing_out_everywhere_ends_all_of_that_users_sessions_and_no_one_elses()
    {
        var (otherBrowser, otherUser) = (NewBrowser(factory), NewBrowser(factory));
        await LoginAsync(_client, 500, "octocat");
        await LoginAsync(otherBrowser, 500, "octocat");
        await LoginAsync(otherUser, 501, "hubot");

        (await _client.PostAsync("/api/auth/logout-everywhere", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await _client.GetAsync("/api/auth/me", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await otherBrowser.GetAsync("/api/auth/me", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await GetMeAsync(otherUser))!.Login.ShouldBe("hubot");
    }

    [Fact]
    public async Task Signing_out_everywhere_needs_a_session() =>
        (await _client.PostAsync("/api/auth/logout-everywhere", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

    [Fact]
    public async Task An_earlier_session_in_the_browser_is_never_passed_to_the_next_user()
    {
        var earlier = SessionCookie(await LoginAsync(_client, 600, "first"));
        await LoginAsync(_client, 601, "second");

        (await GetMeAsync(_client))!.Login.ShouldBe("second");
        (await GetMeWithAsync(earlier)).ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Sessions_expire_and_are_extended_while_in_use()
    {
        var cookie = SessionCookie(await LoginAsync(_client, 700, "octocat"));
        var now = DateTimeOffset.UtcNow;

        await SetSessionTimesAsync(700, now.AddDays(-13), now.AddDays(1));
        (await GetMeWithAsync(cookie)).ShouldBe(HttpStatusCode.OK);
        (await GetExpiryAsync(700)).ShouldBeGreaterThan(now.AddDays(13));

        await SetSessionTimesAsync(700, now.AddDays(-15), now.AddDays(-1));
        (await GetMeWithAsync(cookie)).ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static string SessionCookie(HttpResponseMessage res) =>
        res.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("session=")).Split(';')[0];

    private async Task<HttpStatusCode> GetMeWithAsync(string cookie)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var req = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        req.Headers.Add("Cookie", cookie);
        return (await client.SendAsync(req, Ct)).StatusCode;
    }

    private async Task SetSessionTimesAsync(long gitHubId, DateTimeOffset issued, DateTimeOffset expires)
    {
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Sessions
            .Where(s => s.User.GitHubId == gitHubId)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.IssuedAt, issued).SetProperty(s => s.ExpiresAt, expires), Ct);
    }

    private async Task<DateTimeOffset> GetExpiryAsync(long gitHubId)
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Sessions
            .Where(s => s.User.GitHubId == gitHubId).Select(s => s.ExpiresAt).SingleAsync(Ct);
    }

    [Fact]
    public async Task Me_without_a_session_is_unauthorized() =>
        (await _client.GetAsync("/api/auth/me", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
}
