using Api.Features.Auth;
using Api.OpenApi;
using Connectors.Postgres;
using FastEndpoints;
using FastEndpoints.Swagger;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddPostgres(builder.Configuration.GetConnectionString("Default"))
    .AddGitHubLogin(builder.Configuration, builder.Environment.IsDevelopment())
    .AddAuthorization()
    .AddFastEndpoints()
    .SwaggerDocument(o =>
    {
        o.ShortSchemaNames = true;
        o.EnableJWTBearerAuth = false;
        o.DocumentSettings = s =>
        {
            s.Title = ".NET + React Starter API";
            s.Version = "v1";
            s.SchemaSettings.SchemaProcessors.Add(new RequireNonNullableProperties());
        };
    });

var app = builder.Build();

if (app.Environment.IsDevelopment())
    await app.Services.MigratePostgresAsync();

// The web server passes /api/... through unchanged, so the login callback URL comes out right.
app.UsePathBase("/api");
app.UseRouting();
app.UseAuthentication()
    .UseAuthorization()
    .UseFastEndpoints()
    .UseOpenApi();
app.Run();

public partial class Program;
