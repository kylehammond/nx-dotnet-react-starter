using Api.Features.Auth;
using Connectors.Postgres;
using Connectors.Postgres.Audit;
using FastEndpoints;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Account;

/// <summary>Deletes the user, and with them everything the database links to them: sessions and saved places.</summary>
public sealed class DeleteEndpoint(AppDbContext db) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Delete("/account");
        Description(b => b.ClearDefaultProduces(StatusCodes.Status200OK).Produces(StatusCodes.Status204NoContent));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var userId = SessionStore.UserId(User);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Users.Where(u => u.Id == userId).ExecuteDeleteAsync(ct);
        db.AuditEvents.Add(new AuditEvent { UserId = userId, Action = AuditAction.AccountDeleted });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        await HttpContext.SignOutAsync();
        await Send.NoContentAsync(ct);
    }
}
