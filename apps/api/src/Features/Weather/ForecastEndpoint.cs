using Api.Features.Auth;
using Api.Hosting;
using Connectors.OpenMeteo;
using Connectors.Postgres;
using FastEndpoints;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Weather;

public sealed record ForecastRequest([property: RouteParam] Guid Id);

public sealed class ForecastEndpoint(AppDbContext db, OpenMeteoClient weather) : Endpoint<ForecastRequest, Forecast>
{
    public override void Configure()
    {
        Get("/weather/places/{Id}/forecast");
        Options(b => b.RequireRateLimiting(RateLimits.Weather));
        Description(b => b.ProducesProblemFE(StatusCodes.Status404NotFound).ProducesProblemFE(StatusCodes.Status503ServiceUnavailable));
    }

    public override async Task HandleAsync(ForecastRequest req, CancellationToken ct)
    {
        var userId = SessionStore.UserId(User);
        var place = await db.SavedPlaces.AsNoTracking().SingleOrDefaultAsync(p => p.Id == req.Id && p.UserId == userId, ct);
        if (place is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }
        await Send.OkAsync(await this.AskAsync(weather.GetForecastAsync(place.Latitude, place.Longitude, ct)), ct);
    }
}
