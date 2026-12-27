using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Shouldly;

namespace Api.Tests;

public sealed class ErrorTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/api/auth/me", HttpStatusCode.Unauthorized)]
    [InlineData("/api/nope", HttpStatusCode.NotFound)]
    public async Task Errors_are_problems_with_a_reference(string path, HttpStatusCode expected)
    {
        var res = await factory.CreateClient().GetAsync(path, Ct);

        res.StatusCode.ShouldBe(expected);
        await ShouldBeProblemAsync(res);
    }

    [Fact]
    public async Task Invalid_input_says_what_is_wrong_in_the_same_format()
    {
        var res = await factory.CreateClient().PostAsJsonAsync("/api/browser-errors", new { message = "", page = "/" }, Ct);

        res.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await ShouldBeProblemAsync(res);
        problem.GetProperty("errors")[0].GetProperty("name").GetString().ShouldBe("message");
    }

    [Fact]
    public async Task Requests_are_logged_without_their_query_string()
    {
        var logs = new LogCollector();
        await using var app = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<ILoggerProvider>(logs)));

        await app.CreateClient().GetAsync("/api/auth/me?code=secret", Ct);
        await app.CreateClient().GetAsync("/api/health/ready", Ct);

        logs.Lines.ShouldContain(l => l.StartsWith("GET /api/auth/me answered 401"));
        logs.Lines.ShouldNotContain(l => l.StartsWith("GET") && (l.Contains("secret") || l.Contains("health")));
    }

    [Fact]
    public async Task Browser_errors_reach_the_logs_but_only_so_many()
    {
        var logs = new LogCollector();
        await using var app = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<ILoggerProvider>(logs)));
        var client = app.CreateClient();
        Task<HttpResponseMessage> Report() => client.PostAsJsonAsync("/api/browser-errors", new { message = "broken page", page = "/account" }, Ct);

        (await Report()).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        logs.Lines.ShouldContain(l => l.StartsWith("Browser error on /account: broken page"));

        for (var i = 1; i < Hosting.RateLimits.PerMinute; i++) await Report();
        (await Report()).StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    private static async Task<JsonElement> ShouldBeProblemAsync(HttpResponseMessage res)
    {
        res.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        var problem = await res.Content.ReadFromJsonAsync<JsonElement>(Ct);
        problem.GetProperty("status").GetInt32().ShouldBe((int)res.StatusCode);
        problem.GetProperty("traceId").GetString()!.Length.ShouldBe(32);
        return problem;
    }
}

public sealed class LogCollector : ILoggerProvider, ILogger
{
    public ConcurrentQueue<string> Lines { get; } = new();
    public ILogger CreateLogger(string categoryName) => this;
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        Lines.Enqueue(formatter(state, exception));
    public void Dispose() { }
}
