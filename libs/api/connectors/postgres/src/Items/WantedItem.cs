using Connectors.Postgres.Users;

namespace Connectors.Postgres.Items;

/// <summary>Something someone wants to buy. Only they can see it.</summary>
public sealed class WantedItem
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required Guid UserId { get; init; }
    public User User { get; init; } = null!;

    /// <summary>A product name, a SKU or a link, as it was typed.</summary>
    public required string Text { get; set; }
    public string? Note { get; set; }

    /// <summary>In US dollars.</summary>
    public decimal? TargetPrice { get; set; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
}
