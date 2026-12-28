using Api.Features.Auth;
using Connectors.Postgres;
using Connectors.Postgres.Audit;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Account;

public sealed record ActivityResponse(DateTimeOffset At, AuditAction Action);

/// <summary>The latest things that happened to your account, so you can spot a sign-in that wasn't you.</summary>
public sealed class ActivityEndpoint(AppDbContext db) : EndpointWithoutRequest<IReadOnlyList<ActivityResponse>>
{
    private const int Latest = 10;

    public override void Configure() => Get("/account/activity");

    public override async Task HandleAsync(CancellationToken ct)
    {
        var userId = SessionStore.UserId(User);
        await Send.OkAsync(await db.AuditEvents
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.Id)
            .Take(Latest)
            .Select(e => new ActivityResponse(e.At, e.Action))
            .ToListAsync(ct), ct);
    }
}
