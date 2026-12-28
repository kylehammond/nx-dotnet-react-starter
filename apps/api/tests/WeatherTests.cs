using System.Net;
using System.Net.Http.Json;
using Api.Features.Weather;
using Connectors.OpenMeteo;
using Shouldly;

namespace Api.Tests;

public sealed class WeatherTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly SavePlaceRequest Oslo = new("Oslo", "Oslo", "Norway", 59.91, 10.75);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Search_save_forecast_and_remove()
    {
        var me = await factory.SignedInAsync(1);

        var found = await me.GetFromJsonAsync<Place[]>("/api/weather/search?name=oslo", Ct);
        found!.Single().ShouldBe(new Place("Oslo", "Oslo", "Norway", 59.91, 10.75));

        var saved = await SaveAsync(me, Oslo);
        (await ListAsync(me)).ShouldBe([saved]);

        var forecast = await me.GetFromJsonAsync<Forecast>($"/api/weather/places/{saved.Id}/forecast", Ct);
        forecast!.Temperature.ShouldBe(3.9);
        forecast.Days.Single().Conditions.ShouldBe("Rain");

        (await me.DeleteAsync($"/api/weather/places/{saved.Id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ListAsync(me)).ShouldBeEmpty();
    }

    [Fact]
    public async Task No_one_else_can_see_or_remove_your_places()
    {
        var (me, other) = (await factory.SignedInAsync(2), await factory.SignedInAsync(3));
        var mine = await SaveAsync(me, Oslo);

        (await ListAsync(other)).ShouldBeEmpty();
        (await other.GetAsync($"/api/weather/places/{mine.Id}/forecast", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await other.DeleteAsync($"/api/weather/places/{mine.Id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ListAsync(me)).ShouldBe([mine]);
    }

    [Theory]
    [InlineData("GET", "/api/weather/search?name=oslo")]
    [InlineData("GET", "/api/weather/places")]
    [InlineData("POST", "/api/weather/places")]
    [InlineData("DELETE", "/api/weather/places/00000000-0000-0000-0000-000000000001")]
    [InlineData("GET", "/api/weather/places/00000000-0000-0000-0000-000000000001/forecast")]
    public async Task Everything_needs_a_session(string method, string url)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), url);
        (await factory.CreateClient().SendAsync(request, Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Bad_input_duplicates_and_too_many_places_are_refused()
    {
        var me = await factory.SignedInAsync(4);
        (await ReasonAsync(await me.GetAsync("/api/weather/search?name=x", Ct))).ShouldContain("at least 2");
        (await ReasonAsync(await me.PostAsJsonAsync("/api/weather/places", Oslo with { Latitude = 91 }, Ct))).ShouldContain("between -90 and 90");

        await SaveAsync(me, Oslo);
        (await ReasonAsync(await me.PostAsJsonAsync("/api/weather/places", Oslo, Ct))).ShouldContain("already saved");

        for (var i = 1; i < SavePlaceEndpoint.MaxPlaces; i++) await SaveAsync(me, Oslo with { Longitude = i });
        (await ReasonAsync(await me.PostAsJsonAsync("/api/weather/places", Oslo with { Longitude = 99 }, Ct))).ShouldContain("up to 10");
    }

    [Fact]
    public async Task Says_so_when_the_weather_service_is_down()
    {
        await using var app = new ApiFactory();
        await app.InitializeAsync();
        app.Weather.IsDown = true;

        var res = await (await app.SignedInAsync(5)).GetAsync("/api/weather/search?name=oslo", Ct);

        (await ReasonAsync(res, HttpStatusCode.ServiceUnavailable)).ShouldContain("isn't answering");
    }

    private static async Task<SavedPlaceResponse> SaveAsync(HttpClient browser, SavePlaceRequest place)
    {
        var res = await browser.PostAsJsonAsync("/api/weather/places", place, Ct);
        res.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await res.Content.ReadFromJsonAsync<SavedPlaceResponse>(Ct))!;
    }

    private static async Task<SavedPlaceResponse[]> ListAsync(HttpClient browser) =>
        (await browser.GetFromJsonAsync<SavedPlaceResponse[]>("/api/weather/places", Ct))!;

    private static async Task<string> ReasonAsync(HttpResponseMessage res, HttpStatusCode expected = HttpStatusCode.BadRequest)
    {
        res.StatusCode.ShouldBe(expected);
        return (await res.Content.ReadFromJsonAsync<Problem>(Ct))!.Errors.Single().Reason;
    }

    private sealed record Problem(ProblemError[] Errors);
    private sealed record ProblemError(string Name, string Reason);
}
