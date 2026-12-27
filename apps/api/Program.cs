using Api.Data;
using Api.Features.Auth;
using Api.OpenApi;
using FastEndpoints;
using FastEndpoints.Swagger;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));
builder.Services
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
{
    using var scope = app.Services.CreateScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

// The web server passes /api/... through unchanged, so the login callback URL comes out right.
app.UsePathBase("/api");
app.UseRouting();
app.UseAuthentication()
    .UseAuthorization()
    .UseFastEndpoints()
    .UseOpenApi();
app.Run();

public partial class Program;
