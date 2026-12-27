using FastEndpoints;
using Microsoft.AspNetCore.Authentication;

namespace Api.Features.Auth.Logout;

public sealed class LogoutEndpoint : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("/auth/logout");
        AllowAnonymous();
        Description(b => b.ClearDefaultProduces().Produces(StatusCodes.Status204NoContent));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        await HttpContext.SignOutAsync();
        await Send.NoContentAsync(ct);
    }
}
