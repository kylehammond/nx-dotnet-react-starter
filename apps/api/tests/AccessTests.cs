using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Api.Features.Auth;
using Connectors.Postgres;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;

namespace Api.Tests;

public sealed class AccessTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly WebApplicationFactoryClientOptions NoRedirects = new() { AllowAutoRedirect = false };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(null, 1, true)]
    [InlineData("", 1, true)]
    [InlineData("1, 2", 2, true)]
    [InlineData("1, 2", 3, false)]
    public void Only_listed_people_may_sign_in_when_there_is_a_list(string? setting, long id, bool allowed) =>
        new AllowedUsers(setting).Includes(id).ShouldBe(allowed);

    [Fact]
    public void A_typo_in_the_list_is_an_error() => Should.Throw<FormatException>(() => new AllowedUsers("1,octocat"));

    [Fact]
    public async Task Someone_not_on_the_list_gets_no_account_and_loses_their_session()
    {
        var cookie = Cookie(await SignInAsync(factory, 70));

        await using var restricted = factory.WithWebHostBuilder(b => b.UseSetting("Connectors:GitHub:AllowedUserIds", "71"));

        // Signed in before the list changed.
        (await MeAsync(restricted, cookie)).ShouldBe(HttpStatusCode.Unauthorized);
        (await MeAsync(factory, cookie)).ShouldBe(HttpStatusCode.OK);

        // New to the app.
        (await SignInAsync(restricted, 72)).Headers.Location!.OriginalString.ShouldBe("/login?problem=not-allowed");
        using var scope = factory.Services.CreateScope();
        (await scope.ServiceProvider.GetRequiredService<AppDbContext>().Users.AnyAsync(u => u.GitHubId == 72, Ct)).ShouldBeFalse();

        (await SignInAsync(restricted, 71)).Headers.Location!.OriginalString.ShouldBe("/weather");
    }

    [Fact]
    public async Task Session_keys_can_be_encrypted_with_a_certificate_and_still_work_after_a_restart()
    {
        await using var app = new ApiFactory();
        await app.InitializeAsync();
        // Starting without a certificate made an unencrypted key. The setting only affects new ones.
        using (var setup = app.Services.CreateScope())
            await setup.ServiceProvider.GetRequiredService<AppDbContext>().DataProtectionKeys.ExecuteDeleteAsync(Ct);
        var file = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(file, NewCertificate(), Ct);
            void Encrypted(IWebHostBuilder b) => b.UseSetting("Connectors:Postgres:KeyCertificateFile", file);

            await using var first = app.WithWebHostBuilder(Encrypted);
            var cookie = Cookie(await SignInAsync(first, 80, app));

            using var scope = first.Services.CreateScope();
            var keys = await scope.ServiceProvider.GetRequiredService<AppDbContext>().DataProtectionKeys.Select(k => k.Xml!).ToListAsync(Ct);
            keys.ShouldNotBeEmpty();
            keys.ShouldAllBe(xml => xml.Contains("EncryptedData") && !xml.Contains("<value>"));

            await using var restarted = app.WithWebHostBuilder(Encrypted);
            (await MeAsync(restarted, cookie)).ShouldBe(HttpStatusCode.OK);
        }
        finally
        {
            File.Delete(file);
        }
    }

    private static string NewCertificate()
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        return certificate.ExportCertificatePem() + "\n" + rsa.ExportPkcs8PrivateKeyPem();
    }

    private Task<HttpResponseMessage> SignInAsync(WebApplicationFactory<Program> app, long id) => SignInAsync(app, id, factory);

    private static async Task<HttpResponseMessage> SignInAsync(WebApplicationFactory<Program> app, long id, ApiFactory owner)
    {
        (owner.GitHub.Id, owner.GitHub.Login) = (id, $"user{id}");
        var browser = app.CreateClient(NoRedirects);
        var start = await browser.GetAsync("/api/auth/login", Ct);
        var state = QueryHelpers.ParseQuery(start.Headers.Location!.Query)["state"].ToString();
        return await browser.GetAsync($"/api/auth/github/callback?code=abc&state={Uri.EscapeDataString(state)}", Ct);
    }

    private static string Cookie(HttpResponseMessage res) =>
        res.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("session=")).Split(';')[0];

    private static async Task<HttpStatusCode> MeAsync(WebApplicationFactory<Program> app, string cookie)
    {
        using var me = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        me.Headers.Add("Cookie", cookie);
        return (await app.CreateClient().SendAsync(me, Ct)).StatusCode;
    }
}
