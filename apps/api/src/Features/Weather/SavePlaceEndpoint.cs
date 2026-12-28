using Api.Features.Auth;
using Connectors.Postgres;
using Connectors.Postgres.Places;
using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Weather;

public sealed record SavePlaceRequest(string Name, string? Region, string? Country, double Latitude, double Longitude);

public sealed class SavePlaceValidator : Validator<SavePlaceRequest>
{
    public SavePlaceValidator()
    {
        RuleFor(r => r.Name).NotEmpty().MaximumLength(SavedPlaceConfiguration.MaxText);
        RuleFor(r => r.Region).MaximumLength(SavedPlaceConfiguration.MaxText);
        RuleFor(r => r.Country).MaximumLength(SavedPlaceConfiguration.MaxText);
        RuleFor(r => r.Latitude).InclusiveBetween(-90, 90);
        RuleFor(r => r.Longitude).InclusiveBetween(-180, 180);
    }
}

public sealed class SavePlaceEndpoint(AppDbContext db) : Endpoint<SavePlaceRequest, SavedPlaceResponse>
{
    /// <summary>The page asks for every place's forecast at once, so keep the list short.</summary>
    public const int MaxPlaces = 10;

    public override void Configure() => Post("/weather/places");

    public override async Task HandleAsync(SavePlaceRequest req, CancellationToken ct)
    {
        var userId = SessionStore.UserId(User);
        var saved = await db.SavedPlaces.AsNoTracking().Where(p => p.UserId == userId).ToListAsync(ct);
        if (saved.Any(p => p.Latitude == req.Latitude && p.Longitude == req.Longitude))
            ThrowError("You've already saved this place.");
        if (saved.Count >= MaxPlaces)
            ThrowError($"You can save up to {MaxPlaces} places. Remove one first.");

        var place = new SavedPlace
        {
            UserId = userId,
            Name = req.Name,
            Region = req.Region,
            Country = req.Country,
            Latitude = req.Latitude,
            Longitude = req.Longitude,
        };
        db.SavedPlaces.Add(place);
        await db.SaveChangesAsync(ct);
        await Send.OkAsync(SavedPlaceResponse.From(place), ct);
    }
}
