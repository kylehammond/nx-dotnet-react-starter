using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Connectors.Postgres;

public static class PostgresConnector
{
    /// <summary>
    /// Also keeps the keys that protect session cookies in the database, so restarts don't sign everyone out. With a
    /// <c>KeyCertificateFile</c>, a PEM file holding a certificate and its private key, they are stored encrypted.
    /// </summary>
    public static IServiceCollection AddPostgresConnector(this IServiceCollection services, IConfiguration settings)
    {
        services.AddDbContext<AppDbContext>(o => o.UseNpgsql(settings["ConnectionString"]).UseSnakeCaseNamingConvention());
        services.AddHealthChecks().AddCheck<PostgresHealthCheck>("postgres");
        var keys = services.AddDataProtection().SetApplicationName("starter").PersistKeysToDbContext<AppDbContext>();
        if (settings["KeyCertificateFile"] is { Length: > 0 } file)
            keys.ProtectKeysWithCertificate(X509Certificate2.CreateFromPemFile(file));
        return services;
    }

    /// <summary>Creates the database if needed and brings its tables up to date.</summary>
    public static async Task MigratePostgresAsync(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }
}
