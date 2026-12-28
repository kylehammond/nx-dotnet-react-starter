using Connectors.Postgres;
using Connectors.Postgres.Audit;
using FastEndpoints;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Auth;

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
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Sessions.Where(s => s.UserId == userId).ExecuteDeleteAsync(ct);
        db.AuditEvents.Add(new AuditEvent { UserId = userId, Action = AuditAction.SignedOutEverywhere });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        await HttpContext.SignOutAsync();
        await Send.NoContentAsync(ct);
    }
}
