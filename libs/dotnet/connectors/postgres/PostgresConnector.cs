using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Connectors.Postgres;

public static class PostgresConnector
{
    public static IServiceCollection AddPostgres(this IServiceCollection services, string? connectionString) =>
        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(connectionString));

    /// <summary>Creates the database if needed and brings its tables up to date.</summary>
    public static async Task MigratePostgresAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }
}
