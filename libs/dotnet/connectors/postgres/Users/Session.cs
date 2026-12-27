namespace Connectors.Postgres.Users;

/// <summary>One signed-in browser. Deleting the row signs it out.</summary>
public sealed class Session
{
    /// <summary>A hash of the key in the cookie, so reading this table isn't enough to use a session.</summary>
    public required byte[] KeyHash { get; init; }
    public required Guid UserId { get; init; }
    public User User { get; init; } = null!;
    public required DateTimeOffset IssuedAt { get; set; }
    public required DateTimeOffset ExpiresAt { get; set; }
}
