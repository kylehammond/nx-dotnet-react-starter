using Api.Features.Auth;
using Connectors.Postgres;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Items;

public sealed record RemoveItemRequest([property: RouteParam] Guid Id);

public sealed class RemoveItemEndpoint(AppDbContext db) : Endpoint<RemoveItemRequest>
{
    public override void Configure()
    {
        Delete("/items/{Id}");
        Description(b => b.ClearDefaultProduces(StatusCodes.Status200OK).Produces(StatusCodes.Status204NoContent).ProducesProblemFE(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(RemoveItemRequest req, CancellationToken ct)
    {
        var userId = SessionStore.UserId(User);
        var removed = await db.WantedItems.Where(i => i.Id == req.Id && i.UserId == userId).ExecuteDeleteAsync(ct);
        await (removed == 0 ? Send.NotFoundAsync(ct) : Send.NoContentAsync(ct));
    }
}
