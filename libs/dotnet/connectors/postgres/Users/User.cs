namespace Connectors.Postgres.Users;

public sealed class User
{
    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>GitHub's own ID, which never changes; people can rename their login.</summary>
    public required long GitHubId { get; init; }
    public required string Login { get; set; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
