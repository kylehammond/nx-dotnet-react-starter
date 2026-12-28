using System.Net;

namespace Api.Tests;

/// <summary>Answers the calls the API makes for the weather.</summary>
public sealed class FakeOpenMeteo : HttpMessageHandler
{
    public bool IsDown { get; set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
        Task.FromResult(new HttpResponseMessage(IsDown ? HttpStatusCode.BadGateway : HttpStatusCode.OK)
        {
            Content = new StringContent(request.RequestUri!.AbsolutePath == "/v1/search"
                ? """{"results":[{"name":"Oslo","latitude":59.91,"longitude":10.75,"country":"Norway","admin1":"Oslo"}]}"""
                : """
                  {"current":{"temperature_2m":3.9,"weather_code":51},
                   "daily":{"time":["2026-12-27"],"weather_code":[63],"temperature_2m_max":[7.9],"temperature_2m_min":[3.4]}}
                  """),
        });
}
