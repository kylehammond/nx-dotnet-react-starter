using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace Connectors.OpenMeteo;

public sealed record Place(string Name, string? Region, string? Country, double Latitude, double Longitude);

/// <summary>Temperatures are in Celsius. The days start with today, where the place is.</summary>
public sealed record Forecast(double Temperature, string Conditions, IReadOnlyList<ForecastDay> Days);
public sealed record ForecastDay(DateOnly Date, string Conditions, double Low, double High);

/// <summary>Open-Meteo didn't answer, or answered with something we don't understand.</summary>
public sealed class OpenMeteoUnavailableException(Exception inner) : Exception("Open-Meteo is unavailable", inner);

public sealed class OpenMeteoClient(HttpClient http, IOptions<OpenMeteoOptions> options)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
    };

    public async Task<IReadOnlyList<Place>> SearchAsync(string name, CancellationToken ct)
    {
        var reply = await GetAsync<SearchReply>($"{options.Value.SearchUrl}?name={Uri.EscapeDataString(name)}&count=5", ct);
        // It leaves the list out when nothing matches.
        return [.. (reply.Results ?? []).Select(r => new Place(r.Name, r.Admin1, r.Country, r.Latitude, r.Longitude))];
    }

    public async Task<Forecast> GetForecastAsync(double latitude, double longitude, CancellationToken ct)
    {
        var url = string.Create(CultureInfo.InvariantCulture,
            $"{options.Value.ForecastUrl}?latitude={latitude}&longitude={longitude}&current=temperature_2m,weather_code" +
            $"&daily=weather_code,temperature_2m_max,temperature_2m_min&timezone=auto&forecast_days=5");
        var reply = await GetAsync<ForecastReply>(url, ct);

        // Each day's values are in separate lists that line up.
        var daily = reply.Daily;
        var days = daily.Time.Zip(daily.WeatherCode).Zip(daily.Low.Zip(daily.High), (day, temperature) =>
            new ForecastDay(day.First, Describe(day.Second), temperature.First, temperature.Second));
        return new Forecast(reply.Current.Temperature, Describe(reply.Current.WeatherCode), [.. days]);
    }

    private async Task<T> GetAsync<T>(string url, CancellationToken ct)
    {
        try
        {
            return (await http.GetFromJsonAsync<T>(url, Json, ct))!;
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            throw new OpenMeteoUnavailableException(e);
        }
    }

    /// <summary>Weather codes from the World Meteorological Organization.</summary>
    private static string Describe(int code) => code switch
    {
        0 => "Clear",
        1 or 2 => "Partly cloudy",
        3 => "Cloudy",
        45 or 48 => "Fog",
        >= 51 and <= 57 => "Drizzle",
        >= 61 and <= 67 or >= 80 and <= 82 => "Rain",
        >= 71 and <= 77 or 85 or 86 => "Snow",
        >= 95 and <= 99 => "Thunderstorm",
        _ => "Unknown",
    };

    private sealed record SearchReply(SearchResult[]? Results = null);
    private sealed record SearchResult(string Name, double Latitude, double Longitude, string? Admin1 = null, string? Country = null);
    private sealed record ForecastReply(CurrentReply Current, DailyReply Daily);
    private sealed record CurrentReply([property: JsonPropertyName("temperature_2m")] double Temperature, int WeatherCode);
    private sealed record DailyReply(
        DateOnly[] Time,
        int[] WeatherCode,
        [property: JsonPropertyName("temperature_2m_min")] double[] Low,
        [property: JsonPropertyName("temperature_2m_max")] double[] High);
}
