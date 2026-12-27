using System.Security.Claims;
using AspNet.Security.OAuth.GitHub;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Connectors.GitHub;

/// <summary>The public details of whoever just signed in with GitHub.</summary>
public sealed record GitHubUser(long Id, string Login);

public static class GitHubConnector
{
    public const string Scheme = GitHubAuthenticationDefaults.AuthenticationScheme;

    public static bool IsConfigured(IConfigurationSection settings) =>
        !string.IsNullOrEmpty(settings["ClientId"]) && !string.IsNullOrEmpty(settings["ClientSecret"]);

    /// <summary>
    /// Adds signing in with GitHub, or does nothing when <paramref name="settings"/> has no ClientId and ClientSecret.
    /// </summary>
    /// <param name="onFailure">Given what went wrong, says where to send them. It gets null when they cancelled.</param>
    /// <param name="getClaims">Turns the GitHub user into the claims to keep in the session.</param>
    public static AuthenticationBuilder AddGitHubConnector(
        this AuthenticationBuilder auth,
        IConfigurationSection settings,
        CookieSecurePolicy secure,
        Func<HttpContext, Exception?, string> onFailure,
        Func<HttpContext, GitHubUser, Task<IEnumerable<Claim>>> getClaims)
    {
        if (!IsConfigured(settings)) return auth;

        return auth.AddGitHub(o =>
        {
            settings.Bind(o);
            o.CallbackPath = "/auth/github/callback";
            o.CorrelationCookie.SameSite = SameSiteMode.Lax;
            o.CorrelationCookie.SecurePolicy = secure;
            o.Events.OnCreatingTicket = async ctx =>
            {
                var user = new GitHubUser(
                    ctx.User.GetProperty("id").GetInt64(),
                    ctx.User.GetProperty("login").GetString()!);
                ctx.Principal = new ClaimsPrincipal(
                    new ClaimsIdentity(await getClaims(ctx.HttpContext, user), ctx.Scheme.Name));
            };
            o.Events.OnAccessDenied = ctx =>
            {
                ctx.Response.Redirect(onFailure(ctx.HttpContext, null));
                ctx.HandleResponse();
                return Task.CompletedTask;
            };
            o.Events.OnRemoteFailure = ctx =>
            {
                ctx.Response.Redirect(onFailure(ctx.HttpContext, ctx.Failure));
                ctx.HandleResponse();
                return Task.CompletedTask;
            };
        });
    }
}
