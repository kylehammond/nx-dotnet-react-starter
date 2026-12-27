using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Connectors.Postgres;

public static class PostgresConnector
{
    /// <summary>Also keeps the keys that protect session cookies in the database, so restarts don't sign everyone out.</summary>
    public static IServiceCollection AddPostgresConnector(this IServiceCollection services, string? connectionString)
    {
        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());
        services.AddHealthChecks().AddCheck<PostgresHealthCheck>("postgres");
        services.AddDataProtection().SetApplicationName("starter").PersistKeysToDbContext<AppDbContext>();
        return services;
    }

    /// <summary>Creates the database if needed and brings its tables up to date.</summary>
    public static async Task MigratePostgresAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }
}
