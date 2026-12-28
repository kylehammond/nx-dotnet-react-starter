using Connectors.Postgres;
using Connectors.Postgres.Audit;
using FastEndpoints;
using Microsoft.AspNetCore.Authentication;

namespace Api.Features.Auth;

public sealed class LogoutEndpoint(AppDbContext db) : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("/auth/logout");
        AllowAnonymous();
        Description(b => b.ClearDefaultProduces().Produces(StatusCodes.Status204NoContent));
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            db.AuditEvents.Add(new AuditEvent { UserId = SessionStore.UserId(User), Action = AuditAction.SignedOut });
            await db.SaveChangesAsync(ct);
        }
        await HttpContext.SignOutAsync();
        await Send.NoContentAsync(ct);
    }
}
