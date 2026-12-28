using Connectors.OpenMeteo;
using FastEndpoints;

namespace Api.Features.Weather;

public static partial class WeatherErrors
{
    /// <summary>Another service being down isn't our bug, so say so rather than answer with a 500.</summary>
    public static async Task<T> AskAsync<T>(this IEndpoint endpoint, Task<T> question)
    {
        try
        {
            return await question;
        }
        catch (OpenMeteoUnavailableException e)
        {
            LogUnavailable(endpoint.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(WeatherErrors)), e);
            ValidationContext.Instance.ThrowError("The weather service isn't answering. Try again in a moment.", StatusCodes.Status503ServiceUnavailable);
            throw;
        }
    }

    [LoggerMessage(LogLevel.Warning, "Open-Meteo is unavailable")]
    private static partial void LogUnavailable(ILogger logger, Exception e);
}
