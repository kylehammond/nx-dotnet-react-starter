using System.Net;
using System.Text.Json;
using Shouldly;

namespace Api.Tests;

public sealed class OpenApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<JsonElement> GetDocumentAsync()
    {
        var ct = TestContext.Current.CancellationToken;
        var res = await _client.GetAsync("/swagger/v1/swagger.json", ct);
        res.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var doc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync(ct), cancellationToken: ct);
        return doc.RootElement.Clone();
    }

    [Fact]
    public async Task Document_lists_auth_paths()
    {
        var paths = (await GetDocumentAsync()).GetProperty("paths");

        paths.TryGetProperty("/auth/register", out _).ShouldBeTrue();
        paths.TryGetProperty("/auth/login", out _).ShouldBeTrue();
        paths.TryGetProperty("/auth/me", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Me_requires_bearer_scheme_but_register_does_not()
    {
        var doc = await GetDocumentAsync();
        var paths = doc.GetProperty("paths");

        var security = paths.GetProperty("/auth/me").GetProperty("get").GetProperty("security");
        var schemeName = security.EnumerateArray().First().EnumerateObject().First().Name;

        var scheme = doc.GetProperty("components").GetProperty("securitySchemes").GetProperty(schemeName);
        scheme.GetProperty("type").GetString().ShouldBe("http");
        scheme.GetProperty("scheme").GetString().ShouldBe("bearer", StringCompareShould.IgnoreCase);

        var register = paths.GetProperty("/auth/register").GetProperty("post");
        (!register.TryGetProperty("security", out var s) || s.GetArrayLength() == 0).ShouldBeTrue();
    }
}
