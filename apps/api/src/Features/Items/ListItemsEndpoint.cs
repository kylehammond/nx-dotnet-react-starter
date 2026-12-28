using Api.Features.Auth;
using Connectors.Postgres;
using Connectors.Postgres.Items;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Items;

public sealed record ItemResponse(Guid Id, string Text, string? Note, decimal? TargetPrice)
{
    public static ItemResponse From(WantedItem i) => new(i.Id, i.Text, i.Note, i.TargetPrice);
}

public sealed class ListItemsEndpoint(AppDbContext db) : EndpointWithoutRequest<IReadOnlyList<ItemResponse>>
{
    public override void Configure() => Get("/items");

    public override async Task HandleAsync(CancellationToken ct)
    {
        var userId = SessionStore.UserId(User);
        var items = await db.WantedItems.AsNoTracking().Where(i => i.UserId == userId).OrderByDescending(i => i.CreatedAt).ToListAsync(ct);
        await Send.OkAsync([.. items.Select(ItemResponse.From)], ct);
    }
}
