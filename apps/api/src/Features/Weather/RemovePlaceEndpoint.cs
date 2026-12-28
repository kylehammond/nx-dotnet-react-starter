using Api.Features.Auth;
using Connectors.Postgres;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Weather;

public sealed record RemovePlaceRequest([property: RouteParam] Guid Id);

public sealed class RemovePlaceEndpoint(AppDbContext db) : Endpoint<RemovePlaceRequest>
{
    public override void Configure()
    {
        Delete("/weather/places/{Id}");
        Description(b => b.ClearDefaultProduces(StatusCodes.Status200OK).Produces(StatusCodes.Status204NoContent).ProducesProblemFE(StatusCodes.Status404NotFound));
    }

    public override async Task HandleAsync(RemovePlaceRequest req, CancellationToken ct)
    {
        var userId = SessionStore.UserId(User);
        var removed = await db.SavedPlaces.Where(p => p.Id == req.Id && p.UserId == userId).ExecuteDeleteAsync(ct);
        await (removed == 0 ? Send.NotFoundAsync(ct) : Send.NoContentAsync(ct));
    }
}
