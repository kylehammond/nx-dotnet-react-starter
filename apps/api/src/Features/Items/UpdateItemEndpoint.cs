using Api.Features.Auth;
using Connectors.Postgres;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Items;

public sealed record UpdateItemRequest([property: RouteParam] Guid Id, string Text, string? Note, decimal? TargetPrice) : IItemDetails;

public sealed class UpdateItemValidator : ItemDetailsValidator<UpdateItemRequest>;

public sealed class UpdateItemEndpoint(AppDbContext db) : Endpoint<UpdateItemRequest, ItemResponse>
{
    public override void Configure()
    {
        Put("/items/{Id}");
        Description(b => b.ProducesProblemFE(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(UpdateItemRequest req, CancellationToken ct)
    {
        var userId = SessionStore.UserId(User);
        var item = await db.WantedItems.SingleOrDefaultAsync(i => i.Id == req.Id && i.UserId == userId, ct);
        if (item is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        item.Text = req.CleanText();
        item.Note = req.CleanNote();
        item.TargetPrice = req.TargetPrice;
        await db.SaveChangesAsync(ct);
        await Send.OkAsync(ItemResponse.From(item), ct);
    }
}
