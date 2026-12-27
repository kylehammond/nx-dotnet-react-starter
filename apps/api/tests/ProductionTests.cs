using System.Net;
using Api.Hosting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;

namespace Api.Tests;

/// <summary>The API as it runs in production: that environment, HTTPS, and serving a (tiny) built web app.</summary>
public sealed class ProductionApiFactory : ApiFactory
{
    private readonly DirectoryInfo _webRoot = Directory.CreateTempSubdirectory("api-tests-");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        File.WriteAllText(Path.Combine(_webRoot.FullName, "index.html"), "<title>web app</title>");
        Directory.CreateDirectory(Path.Combine(_webRoot.FullName, "assets"));
        File.WriteAllText(Path.Combine(_webRoot.FullName, "assets", "app-abc123.js"), "// built");
        builder.UseEnvironment("Production").UseWebRoot(_webRoot.FullName);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        _webRoot.Delete(recursive: true);
    }
}

public sealed class ProductionTests(ProductionApiFactory factory) : IClassFixture<ProductionApiFactory>
{
    private static readonly WebApplicationFactoryClientOptions Https =
        new() { AllowAutoRedirect = false, HandleCookies = false, BaseAddress = new Uri("https://app.example.com") };

    private readonly HttpClient _client = factory.CreateClient(Https);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/")]
    [InlineData("/account")]
    public async Task Pages_get_the_web_app_with_security_headers(string path)
    {
        var res = await _client.GetAsync(path, Ct);

        (await res.Content.ReadAsStringAsync(Ct)).ShouldContain("web app");
        res.Headers.CacheControl!.NoCache.ShouldBeTrue();
        res.Headers.GetValues("Content-Security-Policy").Single().ShouldContain("frame-ancestors 'none'");
        res.Headers.GetValues("X-Content-Type-Options").Single().ShouldBe("nosniff");
        res.Headers.Contains("Strict-Transport-Security").ShouldBeTrue();
    }

    [Fact]
    public async Task Built_files_are_cached_for_good() =>
        (await _client.GetAsync("/assets/app-abc123.js", Ct)).Headers.CacheControl!.ToString().ShouldContain("immutable");

    [Theory]
    [InlineData("/api/nope")]
    [InlineData("/api/swagger/v1/swagger.json")]
    [InlineData("/assets/nope.js")]
    public async Task Unknown_api_addresses_and_files_are_not_the_web_app(string path) =>
        (await _client.GetAsync(path, Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

    [Fact]
    public async Task Ready_when_the_database_is() =>
        (await _client.GetAsync("/health/ready", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

    [Fact]
    public async Task Not_ready_without_a_database()
    {
        await using var broken = factory.WithWebHostBuilder(b =>
            b.UseSetting("Connectors:Postgres:ConnectionString", "Host=127.0.0.1;Port=1;Database=none;Timeout=1"));

        var client = broken.CreateClient(Https);
        (await client.GetAsync("/health/ready", Ct)).StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await client.GetAsync("/health", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Crashes_do_not_reveal_details()
    {
        await using var broken = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
            s.AddSingleton<IAuthenticationSchemeProvider, CrashingSchemeProvider>()));

        var res = await broken.CreateClient(Https).GetAsync("/api/auth/me", Ct);

        res.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        res.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        var body = await res.Content.ReadAsStringAsync(Ct);
        body.ShouldNotContain("private detail");
        body.ShouldContain("\"traceId\":\"");
        res.Headers.Contains("Content-Security-Policy").ShouldBeTrue();
    }

    [Fact]
    public async Task Repeated_sign_in_attempts_are_limited()
    {
        await using var fresh = factory.WithWebHostBuilder(_ => { });
        var client = fresh.CreateClient(Https);
        for (var i = 0; i < RateLimits.PerMinute; i++)
            (await client.GetAsync("/api/auth/login", Ct)).StatusCode.ShouldBe(HttpStatusCode.Redirect);

        (await client.GetAsync("/api/auth/login", Ct)).Headers.Location!.ToString().ShouldBe("/login?problem=busy");
    }

    [Fact]
    public async Task Sessions_are_https_only_and_survive_a_restart()
    {
        var start = await _client.GetAsync("/api/auth/login", Ct);
        var state = QueryHelpers.ParseQuery(start.Headers.Location!.Query)["state"].ToString();
        using var callback = new HttpRequestMessage(HttpMethod.Get, $"/api/auth/github/callback?code=abc&state={Uri.EscapeDataString(state)}");
        callback.Headers.Add("Cookie", CookiePairs(start));
        var signedIn = await _client.SendAsync(callback, Ct);
        var session = signedIn.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("session="));
        session.ShouldContain("secure", Case.Insensitive);

        await using var restarted = factory.WithWebHostBuilder(_ => { });
        using var me = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        me.Headers.Add("Cookie", session.Split(';')[0]);
        (await restarted.CreateClient(Https).SendAsync(me, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public void Refuses_to_start_when_nobody_could_sign_in()
    {
        using var unconfigured = factory.WithWebHostBuilder(b => b.UseSetting("Connectors:GitHub:ClientSecret", ""));
        Should.Throw<InvalidOperationException>(() => unconfigured.CreateClient(Https)).Message.ShouldContain("ClientSecret");
    }

    private static string CookiePairs(HttpResponseMessage res) =>
        string.Join("; ", res.Headers.GetValues("Set-Cookie").Select(c => c.Split(';')[0]));

    private sealed class CrashingSchemeProvider(IOptions<AuthenticationOptions> options) : AuthenticationSchemeProvider(options)
    {
        public override Task<AuthenticationScheme?> GetDefaultAuthenticateSchemeAsync() =>
            throw new InvalidOperationException("private detail");
    }
}
