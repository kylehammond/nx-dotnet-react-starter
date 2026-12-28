namespace Connectors.Postgres.Audit;

/// <summary>
/// One thing that happened to an account. Only ever added, never changed. It holds just our own user ID, with no link to
/// the users table, so the record outlives a deleted account without saying whose it was.
/// </summary>
public sealed class AuditEvent
{
    public long Id { get; init; }
    public DateTimeOffset At { get; init; } = DateTimeOffset.UtcNow;
    public required Guid UserId { get; init; }
    public required AuditAction Action { get; init; }
}

/// <summary>Stored by name, so don't rename these.</summary>
public enum AuditAction
{
    AccountCreated,
    SignedIn,
    SignedOut,
    SignedOutEverywhere,
    AccountDeleted,
}
