using System.Security.Claims;
using System.Threading.RateLimiting;
using Api.Features.Auth;
using Microsoft.AspNetCore.RateLimiting;

namespace Api.Hosting;

/// <summary>Limits on what anyone can call without signing in, and on calls that make us call someone else.</summary>
public static class RateLimits
{
    public const string Login = "login";
    public const string BrowserErrors = "browser-errors";
    public const string Weather = "weather";
    public const int PerMinute = 20;
    public const int WeatherPerMinute = 60;

    public static IServiceCollection AddRateLimits(this IServiceCollection services) => services.AddRateLimiter(o =>
    {
        o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        o.OnRejected = (ctx, _) =>
        {
            // Signing in is a page visit, so send people somewhere that explains the wait.
            if (ctx.HttpContext.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName == Login)
                ctx.HttpContext.Response.Redirect(GitHubLogin.ProblemUrl("busy"));
            return ValueTask.CompletedTask;
        };
        foreach (var policy in (string[])[Login, BrowserErrors])
            o.AddPolicy(policy, ctx => RateLimitPartition.GetFixedWindowLimiter(
                ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = PerMinute, Window = TimeSpan.FromMinutes(1) }));
        o.AddPolicy(Weather, ctx => RateLimitPartition.GetFixedWindowLimiter(
            ctx.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "signed out",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = WeatherPerMinute, Window = TimeSpan.FromMinutes(1) }));
    });
}
