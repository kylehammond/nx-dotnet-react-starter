using Api.Hosting;
using Connectors.OpenMeteo;
using Connectors.Postgres.Places;
using FastEndpoints;
using FluentValidation;

namespace Api.Features.Weather;

public sealed record SearchRequest([property: QueryParam] string Name);

public sealed class SearchValidator : Validator<SearchRequest>
{
    public SearchValidator() => RuleFor(r => r.Name).NotEmpty().MinimumLength(2).MaximumLength(SavedPlaceConfiguration.MaxText);
}

/// <summary>Finds places by name. Saving one is <see cref="SavePlaceEndpoint"/>.</summary>
public sealed class SearchEndpoint(OpenMeteoClient weather) : Endpoint<SearchRequest, IReadOnlyList<Place>>
{
    public override void Configure()
    {
        Get("/weather/search");
        Options(b => b.RequireRateLimiting(RateLimits.Weather));
        Description(b => b.ProducesProblemFE(StatusCodes.Status503ServiceUnavailable));
    }

    public override async Task HandleAsync(SearchRequest req, CancellationToken ct) =>
        await Send.OkAsync(await this.AskAsync(weather.SearchAsync(req.Name.Trim(), ct)), ct);
}
