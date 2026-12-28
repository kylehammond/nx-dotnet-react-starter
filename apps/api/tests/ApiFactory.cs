using System.Data.Common;
using System.Runtime.CompilerServices;
using AspNet.Security.OAuth.GitHub;
using Connectors.OpenMeteo;
using DotNet.Testcontainers.Builders;
using DotNet.Testcontainers.Networks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace Api.Tests;

/// <summary>Boots the real API against a throwaway Postgres 17 container, set up by Flyway (requires Docker).</summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly INetwork _network = new NetworkBuilder().Build();
    private readonly PostgreSqlContainer _postgres;

    public ApiFactory() =>
        _postgres = new PostgreSqlBuilder("postgres:17").WithNetwork(_network).WithNetworkAliases("postgres").Build();

    public FakeGitHub GitHub { get; } = new();
    public FakeOpenMeteo Weather { get; } = new();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        await using var flyway = new ContainerBuilder("flyway/flyway:13.15.0-alpine")
            .WithNetwork(_network)
            .WithResourceMapping(DirectoryPath.Of(MigrationsPath()), DirectoryPath.Of("/flyway/sql"))
            .WithEnvironment("FLYWAY_URL", $"jdbc:postgresql://postgres:5432/{PostgreSqlBuilder.DefaultDatabase}")
            .WithEnvironment("FLYWAY_USER", PostgreSqlBuilder.DefaultUsername)
            .WithEnvironment("FLYWAY_PASSWORD", PostgreSqlBuilder.DefaultPassword)
            .WithEnvironment("FLYWAY_VALIDATE_MIGRATION_NAMING", "true")
            .WithCommand("migrate")
            .Build();
        await flyway.StartAsync();
        if (await flyway.GetExitCodeAsync() != 0)
        {
            var (output, errors) = await flyway.GetLogsAsync();
            throw new InvalidOperationException($"Flyway failed.\n{output}\n{errors}");
        }
    }

    private static string MigrationsPath([CallerFilePath] string thisFile = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "../../../libs/api/connectors/postgres/migrations"));

    public string ConnectionStringFor(string database) =>
        new DbConnectionStringBuilder { ConnectionString = _postgres.GetConnectionString(), ["Database"] = database }.ConnectionString;

    /// <summary>Runs SQL and returns the rows as lines of text.</summary>
    public async Task<string[]> QueryAsync(string database, string sql)
    {
        var result = await _postgres.ExecAsync(["psql", "-U", PostgreSqlBuilder.DefaultUsername, "-d", database, "-v", "ON_ERROR_STOP=1", "-tAc", sql]);
        return result.ExitCode == 0
            ? result.Stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            : throw new InvalidOperationException(result.Stderr);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Connectors:Postgres:ConnectionString", _postgres.GetConnectionString());
        builder.UseSetting("Connectors:GitHub:ClientId", "test-client");
        builder.UseSetting("Connectors:GitHub:ClientSecret", "test-secret");
        builder.ConfigureTestServices(services =>
        {
            services.Configure<GitHubAuthenticationOptions>(
                GitHubAuthenticationDefaults.AuthenticationScheme, o => o.BackchannelHttpHandler = GitHub);
            services.AddHttpClient<OpenMeteoClient>().ConfigurePrimaryHttpMessageHandler(() => Weather);
        });
    }

    /// <summary>A browser that is signed in as this GitHub user.</summary>
    public async Task<HttpClient> SignedInAsync(long gitHubId)
    {
        var browser = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        (GitHub.Id, GitHub.Login) = (gitHubId, $"user{gitHubId}");
        var start = await browser.GetAsync("/api/auth/login");
        var state = QueryHelpers.ParseQuery(start.Headers.Location!.Query)["state"].ToString();
        await browser.GetAsync($"/api/auth/github/callback?code=abc&state={Uri.EscapeDataString(state)}");
        return browser;
    }

    public override async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
        await _network.DisposeAsync();
    }
}
