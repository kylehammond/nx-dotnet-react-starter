using System.Globalization;
using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Connectors.OpenMeteo.Tests;

public sealed class OpenMeteoClientTests
{
    private const string Forecast = """
        {"current":{"temperature_2m":3.9,"weather_code":51},
         "daily":{"time":["2026-12-27","2026-12-28"],"weather_code":[63,0],"temperature_2m_max":[7.9,4.2],"temperature_2m_min":[3.4,-2.8]}}
        """;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Search_returns_matching_places()
    {
        var web = new FakeWeb((HttpStatusCode.OK, """
            {"results":[{"name":"Oslo","latitude":59.91,"longitude":10.75,"country":"Norway","admin1":"Oslo"},{"name":"Atlantis","latitude":1,"longitude":2}]}
            """));

        var places = await Client(web).SearchAsync("São & co", Ct);

        places.ShouldBe([new Place("Oslo", "Oslo", "Norway", 59.91, 10.75), new Place("Atlantis", null, null, 1, 2)]);
        web.Urls.Single().ShouldContain("name=S%C3%A3o%20%26%20co&");
    }

    [Fact]
    public async Task Search_without_matches_is_empty() =>
        (await Client(new FakeWeb((HttpStatusCode.OK, """{"generationtime_ms":0.3}"""))).SearchAsync("zzz", Ct)).ShouldBeEmpty();

    [Fact]
    public async Task Forecast_puts_each_days_values_together()
    {
        var web = new FakeWeb((HttpStatusCode.OK, Forecast));
        // A culture with decimal commas must not end up in the URL.
        CultureInfo.CurrentCulture = new CultureInfo("nb-NO");

        var forecast = await Client(web).GetForecastAsync(59.91, -10.75, Ct);

        web.Urls.Single().ShouldContain("latitude=59.91&longitude=-10.75&");
        (forecast.Temperature, forecast.Conditions).ShouldBe((3.9, "Drizzle"));
        forecast.Days.ShouldBe([
            new ForecastDay(new DateOnly(2026, 12, 27), "Rain", 3.4, 7.9),
            new ForecastDay(new DateOnly(2026, 12, 28), "Clear", -2.8, 4.2),
        ]);
    }

    [Fact]
    public async Task A_brief_failure_is_retried()
    {
        var web = new FakeWeb((HttpStatusCode.ServiceUnavailable, ""), (HttpStatusCode.OK, Forecast));
        (await Client(web).GetForecastAsync(1, 2, Ct)).Temperature.ShouldBe(3.9);
        web.Urls.Count.ShouldBe(2);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, "{}")]
    [InlineData(HttpStatusCode.OK, "not json")]
    [InlineData(HttpStatusCode.OK, """{"current":null}""")]
    public async Task Anything_unexpected_means_unavailable(HttpStatusCode status, string body) =>
        await Should.ThrowAsync<OpenMeteoUnavailableException>(() => Client(new FakeWeb((status, body))).GetForecastAsync(1, 2, Ct));

    private static OpenMeteoClient Client(FakeWeb web) => new ServiceCollection()
        .AddOpenMeteoConnector(new ConfigurationBuilder().Build())
        .ConfigureHttpClientDefaults(b => b.ConfigurePrimaryHttpMessageHandler(() => web))
        .BuildServiceProvider()
        .GetRequiredService<OpenMeteoClient>();

    /// <summary>Gives the replies in order, repeating the last one.</summary>
    private sealed class FakeWeb(params (HttpStatusCode Status, string Body)[] replies) : HttpMessageHandler
    {
        public List<string> Urls { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Urls.Add(request.RequestUri!.AbsoluteUri);
            var (status, body) = replies[Math.Min(Urls.Count, replies.Length) - 1];
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }
}
