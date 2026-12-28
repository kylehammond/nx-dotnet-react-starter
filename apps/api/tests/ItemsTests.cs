using System.Net;
using System.Net.Http.Json;
using Api.Features.Items;
using Shouldly;

namespace Api.Tests;

public sealed class ItemsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly AddItemRequest Drill = new("DCD771C2", "For the shelves", 99.95m);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Add_change_list_and_remove()
    {
        var me = await factory.SignedInAsync(1);
        var drill = await AddAsync(me, Drill with { Text = "  DCD771C2 " });
        drill.ShouldBe(new ItemResponse(drill.Id, "DCD771C2", "For the shelves", 99.95m));
        var link = await AddAsync(me, new("https://example.com/p/1", " ", null));
        link.Note.ShouldBeNull();
        (await ListAsync(me)).ShouldBe([link, drill]);

        var res = await me.PutAsJsonAsync($"/api/items/{drill.Id}", new { Text = "Cordless drill", TargetPrice = 80 }, Ct);
        res.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ListAsync(me)).ShouldBe([link, new ItemResponse(drill.Id, "Cordless drill", null, 80)]);

        (await me.DeleteAsync($"/api/items/{link.Id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ListAsync(me)).Single().Id.ShouldBe(drill.Id);
    }

    [Fact]
    public async Task No_one_else_can_see_change_or_remove_your_items()
    {
        var (me, other) = (await factory.SignedInAsync(2), await factory.SignedInAsync(3));
        var mine = await AddAsync(me, Drill);

        (await ListAsync(other)).ShouldBeEmpty();
        (await other.PutAsJsonAsync($"/api/items/{mine.Id}", Drill with { Text = "Theirs" }, Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await other.DeleteAsync($"/api/items/{mine.Id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ListAsync(me)).ShouldBe([mine]);
    }

    [Theory]
    [InlineData("GET", "/api/items")]
    [InlineData("POST", "/api/items")]
    [InlineData("PUT", "/api/items/00000000-0000-0000-0000-000000000001")]
    [InlineData("DELETE", "/api/items/00000000-0000-0000-0000-000000000001")]
    public async Task Everything_needs_a_session(string method, string url)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        (await factory.CreateClient().SendAsync(request, Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Bad_input_is_refused_when_adding_and_changing()
    {
        var me = await factory.SignedInAsync(4);
        var mine = await AddAsync(me, Drill);
        foreach (var bad in (AddItemRequest[])[
            Drill with { Text = " " },
            Drill with { Text = new string('x', 2001) },
            Drill with { Text = "ftp://example.com/drill" },
            Drill with { Note = new string('x', 1001) },
            Drill with { TargetPrice = 0 },
            Drill with { TargetPrice = 1.999m },
            Drill with { TargetPrice = 100_000_000 }])
        {
            (await me.PostAsJsonAsync("/api/items", bad, Ct)).StatusCode.ShouldBe(HttpStatusCode.BadRequest, bad.ToString());
            (await me.PutAsJsonAsync($"/api/items/{mine.Id}", bad, Ct)).StatusCode.ShouldBe(HttpStatusCode.BadRequest, bad.ToString());
        }
        (await ListAsync(me)).ShouldBe([mine]);
    }

    [Fact]
    public async Task The_list_has_a_limit()
    {
        var me = await factory.SignedInAsync(5);
        for (var i = 0; i < AddItemEndpoint.MaxItems; i++) await AddAsync(me, Drill);
        (await me.PostAsJsonAsync("/api/items", Drill, Ct)).StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    private static async Task<ItemResponse> AddAsync(HttpClient browser, AddItemRequest item)
    {
        var res = await browser.PostAsJsonAsync("/api/items", item, Ct);
        res.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await res.Content.ReadFromJsonAsync<ItemResponse>(Ct))!;
    }

    private static async Task<ItemResponse[]> ListAsync(HttpClient browser) =>
        (await browser.GetFromJsonAsync<ItemResponse[]>("/api/items", Ct))!;
}
