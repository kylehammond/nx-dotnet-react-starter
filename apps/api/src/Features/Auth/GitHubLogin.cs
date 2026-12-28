using System.Security.Claims;
using Connectors.GitHub;
using Connectors.Postgres;
using Connectors.Postgres.Audit;
using Connectors.Postgres.Users;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Auth;

/// <summary>GitHub proves who someone is; our own session is an HttpOnly cookie. No tokens reach the browser.</summary>
public static partial class GitHubLogin
{
    public const string LoginClaim = "login";
    private const string Settings = "Connectors:GitHub";

    /// <summary>Stops a production deployment that nobody could sign in to.</summary>
    public static void EnsureConfigured(IConfiguration config)
    {
        if (!GitHubConnector.IsConfigured(config.GetSection(Settings)))
            throw new InvalidOperationException($"Set {Settings}:ClientId and {Settings}:ClientSecret.");
    }

    public static IServiceCollection AddGitHubLogin(this IServiceCollection services, IConfiguration config, bool isDevelopment)
    {
        // Development runs on plain http://localhost.
        var secure = isDevelopment ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;

        services
            .AddSingleton(new AllowedUsers(config[$"{Settings}:AllowedUserIds"]))
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(o =>
            {
                o.Cookie.Name = "session";
                o.Cookie.HttpOnly = true;
                o.Cookie.SameSite = SameSiteMode.Lax;
                o.Cookie.SecurePolicy = secure;
                o.ExpireTimeSpan = TimeSpan.FromDays(14);
                o.SessionStore = new SessionStore();

                // This is an API: answer with a status code rather than redirecting to a login page.
                o.Events.OnRedirectToLogin = ctx => Status(ctx.Response, StatusCodes.Status401Unauthorized);
                o.Events.OnRedirectToAccessDenied = ctx => Status(ctx.Response, StatusCodes.Status403Forbidden);
            })
            // Without credentials the rest of the API still runs; LoginEndpoint explains what's missing.
            .AddGitHubConnector(config.GetSection(Settings), secure, FailureUrl, GetClaimsAsync);
        return services;
    }

    /// <summary>The login page explains each problem; see LoginPage.tsx.</summary>
    public static string ProblemUrl(string problem) => $"/login?problem={problem}";

    private static string FailureUrl(HttpContext http, Exception? failure)
    {
        if (failure is null) return ProblemUrl("cancelled");
        if (failure.GetBaseException() is NotAllowedException) return ProblemUrl("not-allowed");

        // GitHub turning us down, or an attempt that expired, is a warning. Anything else is our own fault.
        var level = failure.GetBaseException() is AuthenticationFailureException ? LogLevel.Warning : LogLevel.Error;
        LogFailed(http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(GitHubLogin)), level, failure);
        return ProblemUrl("failed");
    }

    [LoggerMessage(Message = "Signing in with GitHub failed")]
    private static partial void LogFailed(ILogger logger, LogLevel level, Exception failure);

    /// <summary>Finds or creates our own user for the GitHub account.</summary>
    private static async Task<IEnumerable<Claim>> GetClaimsAsync(HttpContext http, GitHubUser gitHub)
    {
        if (!http.RequestServices.GetRequiredService<AllowedUsers>().Includes(gitHub.Id)) throw new NotAllowedException();

        var db = http.RequestServices.GetRequiredService<AppDbContext>();
        var ct = http.RequestAborted;

        var user = await db.Users.SingleOrDefaultAsync(u => u.GitHubId == gitHub.Id, ct);
        if (user is null)
        {
            db.Users.Add(user = new User { GitHubId = gitHub.Id, Login = gitHub.Login });
            db.AuditEvents.Add(new AuditEvent { UserId = user.Id, Action = AuditAction.AccountCreated });
            // Saved first, so the events are numbered in the order they happened.
            await db.SaveChangesAsync(ct);
        }
        user.Login = gitHub.Login;
        db.AuditEvents.Add(new AuditEvent { UserId = user.Id, Action = AuditAction.SignedIn });
        await db.SaveChangesAsync(ct);

        return ClaimsFor(user);
    }

    public static IEnumerable<Claim> ClaimsFor(User user) =>
        [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(LoginClaim, user.Login)];

    private static Task Status(HttpResponse response, int status)
    {
        response.StatusCode = status;
        return Task.CompletedTask;
    }
}
