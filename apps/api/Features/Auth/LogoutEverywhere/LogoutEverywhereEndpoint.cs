using Connectors.Postgres;
using FastEndpoints;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Auth.LogoutEverywhere;

public sealed class LogoutEverywhereEndpoint(AppDbContext db) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("/auth/logout-everywhere");
        Description(b => b.ClearDefaultProduces(StatusCodes.Status200OK).Produces(StatusCodes.Status204NoContent));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var userId = SessionStore.UserId(User);
        await db.Sessions.Where(s => s.UserId == userId).ExecuteDeleteAsync(ct);
        await HttpContext.SignOutAsync();
        await Send.NoContentAsync(ct);
    }
}
