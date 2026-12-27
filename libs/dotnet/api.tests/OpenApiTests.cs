using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Encodings.Web;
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

    /// <summary>
    /// The typed web client is generated from this snapshot. After changing the API, refresh it with
    /// <c>pnpm nx run api-client:update-spec</c>, then <c>pnpm nx run api-client:generate</c>.
    /// </summary>
    [Fact]
    public async Task Document_matches_the_web_client_snapshot()
    {
        var ct = TestContext.Current.CancellationToken;
        var path = SnapshotPath();
        var current = JsonSerializer.Serialize(await GetDocumentAsync(), SnapshotJson) + "\n";

        if (Environment.GetEnvironmentVariable("UPDATE_OPENAPI") == "1")
            await File.WriteAllTextAsync(path, current, ct);

        (await File.ReadAllTextAsync(path, ct)).ShouldBe(current, "Run: pnpm nx run api-client:update-spec");
    }

    private static readonly JsonSerializerOptions SnapshotJson = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static string SnapshotPath([CallerFilePath] string thisFile = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "../../web/api-client/openapi.json"));
}
