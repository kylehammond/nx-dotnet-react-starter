using System.Security.Claims;
using Api.Data;
using AspNet.Security.OAuth.GitHub;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Auth;

/// <summary>GitHub proves who someone is; our own session is an HttpOnly cookie. No tokens reach the browser.</summary>
public static class GitHubLogin
{
    public const string LoginClaim = "login";

    public static IServiceCollection AddGitHubLogin(this IServiceCollection services, IConfiguration config, bool isDevelopment)
    {
        // Development runs on plain http://localhost.
        var secure = isDevelopment ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;

        var auth = services
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(o =>
            {
                o.Cookie.Name = "session";
                o.Cookie.HttpOnly = true;
                o.Cookie.SameSite = SameSiteMode.Lax;
                o.Cookie.SecurePolicy = secure;
                o.ExpireTimeSpan = TimeSpan.FromDays(14);

                // This is an API: answer with a status code rather than redirecting to a login page.
                o.Events.OnRedirectToLogin = ctx => Status(ctx.Response, StatusCodes.Status401Unauthorized);
                o.Events.OnRedirectToAccessDenied = ctx => Status(ctx.Response, StatusCodes.Status403Forbidden);
            });

        // Without credentials the rest of the API still runs; LoginEndpoint explains what's missing.
        var github = config.GetSection("Auth:GitHub");
        if (string.IsNullOrEmpty(github["ClientId"]) || string.IsNullOrEmpty(github["ClientSecret"]))
            return services;

        auth.AddGitHub(o =>
        {
            github.Bind(o);
            o.CallbackPath = "/auth/github/callback";
            o.CorrelationCookie.SameSite = SameSiteMode.Lax;
            o.CorrelationCookie.SecurePolicy = secure;
            o.Events.OnCreatingTicket = UseOurUserAsync;
            o.Events.OnRemoteFailure = ctx =>
            {
                // Cancelled on GitHub, or the attempt expired.
                ctx.Response.Redirect("/login?failed=true");
                ctx.HandleResponse();
                return Task.CompletedTask;
            };
        });
        return services;
    }

    private static async Task UseOurUserAsync(OAuthCreatingTicketContext ctx)
    {
        var db = ctx.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var ct = ctx.HttpContext.RequestAborted;
        var gitHubId = ctx.User.GetProperty("id").GetInt64();
        var login = ctx.User.GetProperty("login").GetString()!;

        var user = await db.Users().SingleOrDefaultAsync(u => u.GitHubId == gitHubId, ct);
        if (user is null)
            db.Users().Add(user = new User { GitHubId = gitHubId, Login = login });
        else
            user.Login = login;
        await db.SaveChangesAsync(ct);

        ctx.Principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(LoginClaim, user.Login)],
            ctx.Scheme.Name));
    }

    private static Task Status(HttpResponse response, int status)
    {
        response.StatusCode = status;
        return Task.CompletedTask;
    }
}
