using Connectors.Postgres.Users;

namespace Connectors.Postgres.Places;

/// <summary>A place someone wants the weather for. Only they can see it.</summary>
public sealed class SavedPlace
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required Guid UserId { get; init; }
    public User User { get; init; } = null!;
    public required string Name { get; init; }
    public string? Region { get; init; }
    public string? Country { get; init; }
    public required double Latitude { get; init; }
    public required double Longitude { get; init; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
