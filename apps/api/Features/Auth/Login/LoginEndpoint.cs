using AspNet.Security.OAuth.GitHub;
using FastEndpoints;
using Microsoft.AspNetCore.Authentication;

namespace Api.Features.Auth.Login;

/// <summary>Visited by the browser as a page, not called by the web client: it redirects to GitHub.</summary>
public sealed class LoginEndpoint(IAuthenticationSchemeProvider schemes) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/auth/login");
        AllowAnonymous();
        Description(b => b.ExcludeFromDescription());
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        if (await schemes.GetSchemeAsync(GitHubAuthenticationDefaults.AuthenticationScheme) is null)
        {
            await Send.StringAsync(
                "GitHub login isn't set up on this machine. See \"GitHub login\" in CLAUDE.md.",
                StatusCodes.Status503ServiceUnavailable,
                cancellation: ct);
            return;
        }

        await Send.ResultAsync(Results.Challenge(
            new AuthenticationProperties { RedirectUri = "/account", IsPersistent = true },
            [GitHubAuthenticationDefaults.AuthenticationScheme]));
    }
}
