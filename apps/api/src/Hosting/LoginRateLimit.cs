using System.Threading.RateLimiting;
using Api.Features.Auth;

namespace Api.Hosting;

public static class LoginRateLimit
{
    public const string Policy = "login";
    public const int PerMinute = 20;

    public static IServiceCollection AddLoginRateLimit(this IServiceCollection services) => services.AddRateLimiter(o =>
    {
        // Signing in is a page visit, so send people somewhere that explains the wait.
        o.OnRejected = (ctx, _) =>
        {
            ctx.HttpContext.Response.Redirect(GitHubLogin.ProblemUrl("busy"));
            return ValueTask.CompletedTask;
        };
        o.AddPolicy(Policy, ctx => RateLimitPartition.GetFixedWindowLimiter(
            ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = PerMinute, Window = TimeSpan.FromMinutes(1) }));
    });
}
