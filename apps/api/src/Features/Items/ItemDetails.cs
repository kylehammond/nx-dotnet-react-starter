using Connectors.Postgres.Items;
using FastEndpoints;
using FluentValidation;

namespace Api.Features.Items;

/// <summary>What people fill in, both when adding an item and when changing it.</summary>
public interface IItemDetails
{
    string Text { get; }
    string? Note { get; }
    decimal? TargetPrice { get; }
}

public abstract class ItemDetailsValidator<T> : Validator<T> where T : IItemDetails
{
    protected ItemDetailsValidator()
    {
        RuleFor(r => r.Text).NotEmpty().MaximumLength(WantedItemConfiguration.MaxText)
            .Must(BeTextOrWebLink).WithMessage("Only links that start with http:// or https:// can be saved.");
        RuleFor(r => r.Note).MaximumLength(WantedItemConfiguration.MaxNote);
        RuleFor(r => r.TargetPrice).GreaterThan(0)
            .PrecisionScale(WantedItemConfiguration.PricePrecision, WantedItemConfiguration.PriceScale, ignoreTrailingZeros: true);
    }

    private static bool BeTextOrWebLink(string? text) =>
        text?.Contains("://", StringComparison.Ordinal) != true
        || !Uri.TryCreate(text.Trim(), UriKind.Absolute, out var link)
        || link.Scheme == Uri.UriSchemeHttp || link.Scheme == Uri.UriSchemeHttps;
}

public static class ItemDetails
{
    public static string CleanText(this IItemDetails details) => details.Text.Trim();
    public static string? CleanNote(this IItemDetails details) => string.IsNullOrWhiteSpace(details.Note) ? null : details.Note.Trim();
}
