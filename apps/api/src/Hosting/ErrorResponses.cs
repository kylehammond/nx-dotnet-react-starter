using System.Diagnostics;
using FastEndpoints;

namespace Api.Hosting;

/// <summary>Every error is a standard "problem" with a <c>traceId</c>, which finds the matching logs and traces.</summary>
public static class ErrorResponses
{
    public static IServiceCollection AddErrorResponses(this IServiceCollection services) =>
        services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx => ctx.ProblemDetails.Extensions["traceId"] = TraceId(ctx.HttpContext));

    /// <summary>Unhandled exceptions are logged and become a 500 without details. Errors without a body get one.</summary>
    public static void UseErrorResponses(this WebApplication app) => app.UseExceptionHandler().UseStatusCodePages();

    public static void UseErrorResponses(this ErrorOptions errors)
    {
        errors.UseProblemDetails();
        errors.ResponseBuilder = (failures, ctx, status) => new ProblemDetails(failures, ctx.Request.Path, TraceId(ctx), status);
    }

    private static string TraceId(HttpContext ctx) => Activity.Current?.TraceId.ToString() ?? ctx.TraceIdentifier;
}
