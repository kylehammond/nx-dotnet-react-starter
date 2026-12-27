using FastEndpoints;

namespace Api.Features.Auth.Me;

public sealed record MeResponse(string Id, string Email);

public sealed class MeEndpoint : EndpointWithoutRequest<MeResponse>
{
    public override void Configure() => Get("/auth/me");

    public override Task HandleAsync(CancellationToken ct) =>
        Send.OkAsync(new MeResponse(User.FindFirst("sub")!.Value, User.FindFirst("email")!.Value), ct);
}
