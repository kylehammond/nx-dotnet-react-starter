using Api.Data;
using FastEndpoints;
using FastEndpoints.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Auth.Login;

public sealed record LoginRequest(string Email, string Password);

public sealed record LoginResponse(string Token);

public sealed class LoginEndpoint(AppDbContext db, IConfiguration config) : Endpoint<LoginRequest, LoginResponse>
{
    public override void Configure()
    {
        Post("/auth/login");
        AllowAnonymous();
        Description(b => b.Produces(StatusCodes.Status401Unauthorized));
    }

    public override async Task HandleAsync(LoginRequest req, CancellationToken ct)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await db.Users().FirstOrDefaultAsync(u => u.Email == email, ct);

        var ok = user is not null &&
                 new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash, req.Password)
                     != PasswordVerificationResult.Failed;
        if (!ok)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        var token = JwtBearer.CreateToken(o =>
        {
            o.SigningKey = config["Auth:JwtKey"]!;
            o.ExpireAt = DateTime.UtcNow.AddHours(1);
            o.User.Claims.Add(("sub", user!.Id.ToString()));
            o.User.Claims.Add(("email", user.Email));
        });

        await Send.OkAsync(new LoginResponse(token), ct);
    }
}
