using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Api.Features.Auth.Login;
using Api.Features.Auth.Me;
using Api.Features.Auth.Register;
using Shouldly;

namespace Api.Tests;

public sealed class AuthTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    private const string Password = "correct-horse-battery";

    [Fact]
    public async Task Health_is_ok()
    {
        var res = await _client.GetAsync("/health", TestContext.Current.CancellationToken);
        res.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Register_creates_user()
    {
        var email = NewEmail();
        var res = await _client.PostAsJsonAsync("/auth/register", new RegisterRequest(email, Password), TestContext.Current.CancellationToken);

        res.StatusCode.ShouldBe(HttpStatusCode.Created);
        var body = await res.Content.ReadFromJsonAsync<RegisterResponse>(TestContext.Current.CancellationToken);
        body!.Email.ShouldBe(email);
    }

    [Fact]
    public async Task Register_duplicate_email_conflicts_case_insensitively()
    {
        var email = NewEmail();
        var ct = TestContext.Current.CancellationToken;
        (await _client.PostAsJsonAsync("/auth/register", new RegisterRequest(email, Password), ct)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var res = await _client.PostAsJsonAsync("/auth/register", new RegisterRequest(email.ToUpperInvariant(), Password), ct);

        res.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    [Theory]
    [InlineData("not-an-email", Password)]
    [InlineData("ok@example.com", "short")]
    public async Task Register_invalid_input_is_bad_request(string email, string password)
    {
        var res = await _client.PostAsJsonAsync("/auth/register", new RegisterRequest(email, password), TestContext.Current.CancellationToken);
        res.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_returns_token_that_unlocks_me()
    {
        var email = NewEmail();
        var ct = TestContext.Current.CancellationToken;
        await _client.PostAsJsonAsync("/auth/register", new RegisterRequest(email, Password), ct);

        var login = await _client.PostAsJsonAsync("/auth/login", new LoginRequest(email, Password), ct);
        login.StatusCode.ShouldBe(HttpStatusCode.OK);
        var token = (await login.Content.ReadFromJsonAsync<LoginResponse>(ct))!.Token;

        using var req = new HttpRequestMessage(HttpMethod.Get, "/auth/me");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var me = await _client.SendAsync(req, ct);

        me.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await me.Content.ReadFromJsonAsync<MeResponse>(ct))!.Email.ShouldBe(email);
    }

    [Fact]
    public async Task Login_wrong_password_is_unauthorized()
    {
        var email = NewEmail();
        var ct = TestContext.Current.CancellationToken;
        await _client.PostAsJsonAsync("/auth/register", new RegisterRequest(email, Password), ct);

        var res = await _client.PostAsJsonAsync("/auth/login", new LoginRequest(email, "wrong-password-123"), ct);

        res.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_without_token_is_unauthorized()
    {
        var res = await _client.GetAsync("/auth/me", TestContext.Current.CancellationToken);
        res.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
