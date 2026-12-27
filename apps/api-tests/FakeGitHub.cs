using System.Net;
using System.Net.Http.Json;

namespace Api.Tests;

/// <summary>Answers the calls the API makes to GitHub during sign-in.</summary>
public sealed class FakeGitHub : HttpMessageHandler
{
    public long Id { get; set; } = 1;
    public string Login { get; set; } = "octocat";

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
        Task.FromResult(request.RequestUri!.AbsolutePath switch
        {
            "/login/oauth/access_token" => Json(new { access_token = "github-token", token_type = "bearer" }),
            "/user" => Json(new { id = Id, login = Login }),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        });

    private static HttpResponseMessage Json(object body) => new(HttpStatusCode.OK) { Content = JsonContent.Create(body) };
}
