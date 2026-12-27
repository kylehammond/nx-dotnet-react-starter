using System.Net;
using System.Net.Http.Json;
using Api.Features.Auth.Me;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Shouldly;

namespace Api.Tests;

public sealed class AuthTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = NewBrowser(factory);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static HttpClient NewBrowser(ApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    /// <summary>Starts signing in and returns the query string the API sent to GitHub.</summary>
    private static async Task<Dictionary<string, string>> StartAsync(HttpClient browser)
    {
        var res = await browser.GetAsync("/api/auth/login", Ct);
        res.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        res.Headers.Location!.GetLeftPart(UriPartial.Path).ShouldBe("https://github.com/login/oauth/authorize");
        return QueryHelpers.ParseQuery(res.Headers.Location.Query).ToDictionary(q => q.Key, q => q.Value.ToString());
    }

    private async Task<HttpResponseMessage> SignInAsync(HttpClient browser, long gitHubId, string login)
    {
        (factory.GitHub.Id, factory.GitHub.Login) = (gitHubId, login);
        var state = Uri.EscapeDataString((await StartAsync(browser))["state"]);
        return await browser.GetAsync($"/api/auth/github/callback?code=abc&state={state}", Ct);
    }

    private static Task<MeResponse?> GetMeAsync(HttpClient browser) =>
        browser.GetFromJsonAsync<MeResponse>("/api/auth/me", Ct);

    [Fact]
    public async Task Health_is_ok() =>
        (await _client.GetAsync("/health", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

    [Fact]
    public async Task Login_asks_GitHub_to_return_to_the_public_callback_url() =>
        (await StartAsync(_client))["redirect_uri"].ShouldBe("http://localhost/api/auth/github/callback");

    [Fact]
    public async Task Signing_in_starts_a_session_that_scripts_cannot_read()
    {
        var res = await SignInAsync(_client, 100, "octocat");

        res.Headers.Location!.OriginalString.ShouldBe("/account");
        var cookie = res.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("session="));
        cookie.ShouldContain("httponly", Case.Insensitive);
        cookie.ShouldContain("samesite=lax", Case.Insensitive);
        (await GetMeAsync(_client))!.Login.ShouldBe("octocat");
    }

    [Fact]
    public async Task Signing_in_again_keeps_the_user_and_picks_up_a_renamed_login()
    {
        await SignInAsync(_client, 200, "before");
        var first = await GetMeAsync(_client);

        var other = NewBrowser(factory);
        await SignInAsync(other, 200, "after");
        var second = await GetMeAsync(other);

        second!.Id.ShouldBe(first!.Id);
        second.Login.ShouldBe("after");
    }

    [Fact]
    public async Task Cancelling_on_GitHub_returns_to_the_login_page()
    {
        var state = Uri.EscapeDataString((await StartAsync(_client))["state"]);
        var res = await _client.GetAsync($"/api/auth/github/callback?error=access_denied&state={state}", Ct);

        res.Headers.Location!.OriginalString.ShouldBe("/login?failed=true");
        (await _client.GetAsync("/api/auth/me", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_callback_this_browser_did_not_start_is_rejected()
    {
        var state = Uri.EscapeDataString((await StartAsync(NewBrowser(factory)))["state"]);
        var res = await _client.GetAsync($"/api/auth/github/callback?code=abc&state={state}", Ct);

        res.Headers.Location!.OriginalString.ShouldBe("/login?failed=true");
        (await _client.GetAsync("/api/auth/me", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        await SignInAsync(_client, 300, "octocat");
        (await _client.PostAsync("/api/auth/logout", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await _client.GetAsync("/api/auth/me", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_without_a_session_is_unauthorized() =>
        (await _client.GetAsync("/api/auth/me", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
}
