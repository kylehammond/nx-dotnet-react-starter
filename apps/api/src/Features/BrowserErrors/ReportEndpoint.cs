using Api.Hosting;
using FastEndpoints;
using FluentValidation;

namespace Api.Features.BrowserErrors;

public sealed record ReportRequest(string Message, string? Stack, string Page);

public sealed class ReportValidator : Validator<ReportRequest>
{
    public ReportValidator()
    {
        RuleFor(r => r.Message).NotEmpty().MaximumLength(500);
        RuleFor(r => r.Stack).MaximumLength(5000);
        RuleFor(r => r.Page).NotEmpty().MaximumLength(200);
    }
}

/// <summary>Puts errors from people's browsers in our own logs. Anyone can call it, so treat what it logs as a hint.</summary>
public sealed partial class ReportEndpoint(ILogger<ReportEndpoint> logger) : Endpoint<ReportRequest>
{
    public override void Configure()
    {
        Post("/browser-errors");
        AllowAnonymous();
        Options(b => b.RequireRateLimiting(RateLimits.BrowserErrors));
        Description(b => b.ClearDefaultProduces(StatusCodes.Status200OK).Produces(StatusCodes.Status204NoContent));
    }

    public override async Task HandleAsync(ReportRequest req, CancellationToken ct)
    {
        LogBrowserError(req.Page, req.Message, req.Stack);
        await Send.NoContentAsync(ct);
    }

    [LoggerMessage(LogLevel.Warning, "Browser error on {Page}: {Message}\n{Stack}")]
    private partial void LogBrowserError(string page, string message, string? stack);
}
