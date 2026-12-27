using System.Diagnostics;
using System.Security.Claims;

namespace Api.Hosting;

/// <summary>One line per request. Leaves out the query string, because sign-in puts one-time codes there.</summary>
public sealed partial class RequestLog(RequestDelegate next, ILogger<RequestLog> logger)
{
    public async Task InvokeAsync(HttpContext ctx)
    {
        var path = ctx.Request.Path;
        var start = Stopwatch.GetTimestamp();
        await next(ctx);

        // Something polls these every few seconds.
        if (path.StartsWithSegments("/api/health") || path.StartsWithSegments("/health")) return;
        LogRequest(ctx.Request.Method, path, ctx.Response.StatusCode, (long)Stopwatch.GetElapsedTime(start).TotalMilliseconds,
            ctx.User.FindFirstValue(ClaimTypes.NameIdentifier));
    }

    [LoggerMessage(LogLevel.Information, "{Method} {Path} answered {Status} in {Milliseconds} ms for user {UserId}")]
    private partial void LogRequest(string method, string path, int status, long milliseconds, string? userId);
}
