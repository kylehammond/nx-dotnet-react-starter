using Api.Features.Auth;
using Connectors.Postgres;
using Connectors.Postgres.Places;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Weather;

public sealed record SavedPlaceResponse(Guid Id, string Name, string? Region, string? Country)
{
    public static SavedPlaceResponse From(SavedPlace p) => new(p.Id, p.Name, p.Region, p.Country);
}

public sealed class ListPlacesEndpoint(AppDbContext db) : EndpointWithoutRequest<IReadOnlyList<SavedPlaceResponse>>
{
    public override void Configure() => Get("/weather/places");

    public override async Task HandleAsync(CancellationToken ct)
    {
        var userId = SessionStore.UserId(User);
        var places = await db.SavedPlaces.AsNoTracking().Where(p => p.UserId == userId).OrderBy(p => p.CreatedAt).ToListAsync(ct);
        await Send.OkAsync([.. places.Select(SavedPlaceResponse.From)], ct);
    }
}
