using Api.Features.Auth;
using Connectors.Postgres;
using Connectors.Postgres.Items;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Items;

public sealed record AddItemRequest(string Text, string? Note, decimal? TargetPrice) : IItemDetails;

public sealed class AddItemValidator : ItemDetailsValidator<AddItemRequest>;

public sealed class AddItemEndpoint(AppDbContext db) : Endpoint<AddItemRequest, ItemResponse>
{
    /// <summary>The page shows every item at once.</summary>
    public const int MaxItems = 200;

    public override void Configure() => Post("/items");

    public override async Task HandleAsync(AddItemRequest req, CancellationToken ct)
    {
        var userId = SessionStore.UserId(User);
        if (await db.WantedItems.CountAsync(i => i.UserId == userId, ct) >= MaxItems)
            ThrowError($"You can save up to {MaxItems} items. Remove one first.");

        var item = new WantedItem { UserId = userId, Text = req.CleanText(), Note = req.CleanNote(), TargetPrice = req.TargetPrice };
        db.WantedItems.Add(item);
        await db.SaveChangesAsync(ct);
        await Send.OkAsync(ItemResponse.From(item), ct);
    }
}
