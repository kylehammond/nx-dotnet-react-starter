using System.Net;
using Connectors.Postgres;
using Connectors.Postgres.Audit;
using Connectors.Postgres.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Api.Tests;

/// <summary>Rules that new code should follow without anyone having to remember them.</summary>
public sealed class SafetyRulesTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void Only_these_addresses_work_without_signing_in()
    {
        factory.CreateClient();
        var open = factory.Services.GetServices<EndpointDataSource>().SelectMany(s => s.Endpoints).OfType<RouteEndpoint>()
            .Where(e => e.Metadata.GetMetadata<IAuthorizeData>() is null || e.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(e => "/" + e.RoutePattern.RawText!.Trim('/'))
            .Distinct();

        open.ShouldBe(["/auth/login", "/auth/logout", "/browser-errors", "/health", "/health/ready"], ignoreOrder: true);
    }

    [Fact]
    public void Everything_that_belongs_to_a_user_is_deleted_with_them()
    {
        using var scope = factory.Services.CreateScope();
        var owned = scope.ServiceProvider.GetRequiredService<AppDbContext>().Model.GetEntityTypes()
            .Where(t => t.FindProperty("UserId") is not null && t.ClrType != typeof(AuditEvent)).ToList();

        owned.ShouldNotBeEmpty();
        owned.ShouldAllBe(t => t.GetForeignKeys().Any(k =>
            k.PrincipalEntityType.ClrType == typeof(User) && k.IsRequired && k.DeleteBehavior == DeleteBehavior.Cascade));
    }

    [Fact]
    public async Task Weather_calls_are_limited_for_each_person()
    {
        var (me, other) = (await factory.SignedInAsync(90), await factory.SignedInAsync(91));
        const string url = "/api/weather/search?name=oslo";
        for (var i = 0; i < Hosting.RateLimits.WeatherPerMinute; i++)
            (await me.GetAsync(url, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        (await me.GetAsync(url, Ct)).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        (await other.GetAsync(url, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Without_GitHub_keys_the_rest_still_runs_and_login_says_why()
    {
        await using var app = factory.WithWebHostBuilder(b => b.UseSetting("Connectors:GitHub:ClientId", ""));

        (await app.CreateClient().GetAsync("/api/health", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var login = await app.CreateClient().GetAsync("/api/auth/login", Ct);
        login.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await login.Content.ReadAsStringAsync(Ct)).ShouldContain("isn't set up");
    }

    [Fact]
    public async Task Works_with_telemetry_on_even_when_nothing_is_listening()
    {
        await using var app = factory.WithWebHostBuilder(b => b.UseSetting("OTEL_EXPORTER_OTLP_ENDPOINT", "http://127.0.0.1:1"));
        (await app.CreateClient().GetAsync("/api/health", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
