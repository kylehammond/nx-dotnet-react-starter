using Api.Hosting;
using Connectors.GitHub;
using FastEndpoints;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Features.Auth;

/// <summary>Visited by the browser as a page, not called by the web client: it redirects to GitHub.</summary>
public sealed class LoginEndpoint(IAuthenticationSchemeProvider schemes) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/auth/login");
        AllowAnonymous();
        Description(b => b.ExcludeFromDescription());
        Options(b => b.RequireRateLimiting(LoginRateLimit.Policy));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        if (await schemes.GetSchemeAsync(GitHubConnector.Scheme) is null)
        {
            await Send.StringAsync(
                "GitHub login isn't set up on this machine. See \"GitHub login\" in CLAUDE.md.",
                StatusCodes.Status503ServiceUnavailable,
                cancellation: ct);
            return;
        }

        // Only ever go on to a page of our own, or the link could be used to send people somewhere else.
        var next = Query<string>("next", isRequired: false);
        if (!RedirectHttpResult.IsLocalUrl(next)) next = "/account";

        // Always start a new session, rather than reusing one this browser already had.
        await HttpContext.SignOutAsync();
        await Send.ResultAsync(Results.Challenge(
            new AuthenticationProperties { RedirectUri = next, IsPersistent = true },
            [GitHubConnector.Scheme]));
    }
}
