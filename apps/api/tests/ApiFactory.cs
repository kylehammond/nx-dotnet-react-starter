using AspNet.Security.OAuth.GitHub;
using Connectors.Postgres;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace Api.Tests;

/// <summary>Boots the real API against a throwaway Postgres 17 container (requires Docker).</summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

    public FakeGitHub GitHub { get; } = new();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        await Services.MigratePostgresAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Connectors:Postgres:ConnectionString", _postgres.GetConnectionString());
        builder.UseSetting("Connectors:GitHub:ClientId", "test-client");
        builder.UseSetting("Connectors:GitHub:ClientSecret", "test-secret");
        builder.ConfigureTestServices(services => services.Configure<GitHubAuthenticationOptions>(
            GitHubAuthenticationDefaults.AuthenticationScheme, o => o.BackchannelHttpHandler = GitHub));
    }

    public override async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }
}
