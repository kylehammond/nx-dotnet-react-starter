using Api.Data;
using FastEndpoints;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Auth.Register;

public sealed record RegisterRequest(string Email, string Password);

public sealed record RegisterResponse(Guid Id, string Email);

public sealed class RegisterValidator : Validator<RegisterRequest>
{
    public RegisterValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(320);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).MaximumLength(128);
    }
}

public sealed class RegisterEndpoint(AppDbContext db) : Endpoint<RegisterRequest, RegisterResponse>
{
    public override void Configure()
    {
        Post("/auth/register");
        AllowAnonymous();
        Description(b => b
            .ClearDefaultProduces(StatusCodes.Status200OK)
            .Produces<RegisterResponse>(StatusCodes.Status201Created)
            .ProducesProblemFE(StatusCodes.Status409Conflict));
    }

    public override async Task HandleAsync(RegisterRequest req, CancellationToken ct)
    {
        var email = req.Email.Trim().ToLowerInvariant();

        if (await db.Users().AnyAsync(u => u.Email == email, ct))
        {
            AddError(r => r.Email, "Email is already registered.");
            await Send.ErrorsAsync(StatusCodes.Status409Conflict, ct);
            return;
        }

        var user = new User { Email = email, PasswordHash = "" };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, req.Password);
        db.Users().Add(user);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Lost a race with a concurrent registration (unique index on Email).
            AddError(r => r.Email, "Email is already registered.");
            await Send.ErrorsAsync(StatusCodes.Status409Conflict, ct);
            return;
        }

        await Send.ResponseAsync(new RegisterResponse(user.Id, user.Email), StatusCodes.Status201Created, ct);
    }
}
