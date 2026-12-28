using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Connectors.OpenMeteo;

public static class OpenMeteoConnector
{
    /// <summary>Adds <see cref="OpenMeteoClient"/>. It needs no key; the optional settings point it at a stand-in for tests.</summary>
    public static IServiceCollection AddOpenMeteoConnector(this IServiceCollection services, IConfiguration settings)
    {
        services.AddOptions<OpenMeteoOptions>().Bind(settings);
        services.AddHttpClient<OpenMeteoClient>()
            // Retries brief failures, but someone is waiting, so give up after 10 seconds.
            .AddStandardResilienceHandler(o =>
            {
                o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(3);
                o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(10);
                o.Retry.Delay = TimeSpan.FromMilliseconds(500);
            });
        return services;
    }
}

public sealed class OpenMeteoOptions
{
    public string SearchUrl { get; set; } = "https://geocoding-api.open-meteo.com/v1/search";
    public string ForecastUrl { get; set; } = "https://api.open-meteo.com/v1/forecast";
}
