using System.Security.Claims;
using FastEndpoints;

namespace Api.Features.Auth.Me;

public sealed record MeResponse(string Id, string Login);

public sealed class MeEndpoint : EndpointWithoutRequest<MeResponse>
{
    public override void Configure() => Get("/auth/me");

    public override Task HandleAsync(CancellationToken ct) =>
        Send.OkAsync(new MeResponse(
            User.FindFirstValue(ClaimTypes.NameIdentifier)!,
            User.FindFirstValue(GitHubLogin.LoginClaim)!), ct);
}
