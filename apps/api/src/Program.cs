using System.Text.Json.Serialization;
using Api.Features.Auth;
using Api.Hosting;
using Api.OpenApi;
using Connectors.OpenMeteo;
using Connectors.Postgres;
using FastEndpoints;
using FastEndpoints.Swagger;

var builder = WebApplication.CreateBuilder(args);
var isDevelopment = builder.Environment.IsDevelopment();

builder.WebHost.ConfigureKestrel(o =>
{
    o.AddServerHeader = false;
    o.Limits.MaxRequestBodySize = 1024 * 1024;
});
builder.Services
    .AddPostgresConnector(builder.Configuration["Connectors:Postgres:ConnectionString"])
    .AddOpenMeteoConnector(builder.Configuration.GetSection("Connectors:OpenMeteo"))
    .AddGitHubLogin(builder.Configuration, isDevelopment)
    .AddAuthorization()
    .AddErrorResponses()
    .AddRateLimits()
    .AddTelemetry(builder.Configuration)
    .AddFastEndpoints()
    .SwaggerDocument(o =>
    {
        o.ShortSchemaNames = true;
        o.EnableJWTBearerAuth = false;
        o.DocumentSettings = s =>
        {
            s.Title = ".NET + React Starter API";
            s.Version = "v1";
            // Libraries' own comments aren't there on every machine, so the document would differ.
            s.SchemaSettings.UseXmlDocumentation = false;
            s.SchemaSettings.SchemaProcessors.Add(new RequireNonNullableProperties());
        };
    });

var app = builder.Build();

// In production, run `Api migrate` once per release, before starting the new version.
if (args is ["migrate"])
{
    await app.Services.MigratePostgresAsync();
    return;
}
if (isDevelopment)
    await app.Services.MigratePostgresAsync();
else
    GitHubLogin.EnsureConfigured(app.Configuration);

app.UseSecurityHeaders();
app.UseMiddleware<RequestLog>();
app.UseErrorResponses();
if (!isDevelopment)
    app.UseHsts();

// The web server passes /api/... through unchanged, so the login callback URL comes out right.
app.UsePathBase("/api");
app.UseWebAppFiles();
app.UseRouting();
app.UseAuthentication()
    .UseRateLimiter()
    .UseAuthorization()
    .UseFastEndpoints(c =>
    {
        c.Errors.UseErrorResponses();
        c.Serializer.Options.Converters.Add(new JsonStringEnumConverter());
    });
if (isDevelopment)
    app.UseOpenApi();

// /health says the process is up; /health/ready also checks the database.
app.MapHealthChecks("/health/ready");
app.MapWebApp();
app.Run();

public partial class Program;
