using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Connectors.Postgres;
using Connectors.Postgres.Users;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Auth;

/// <summary>Keeps sessions in the database, so they can be ended there. The cookie only holds a random key.</summary>
public sealed class SessionStore : ITicketStore
{
    public async Task<string> StoreAsync(AuthenticationTicket ticket, HttpContext http, CancellationToken ct)
    {
        var db = Db(http);
        var now = DateTimeOffset.UtcNow;
        await db.Sessions.Where(s => s.ExpiresAt < now).ExecuteDeleteAsync(ct);

        var key = WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        db.Sessions.Add(new Session
        {
            KeyHash = Hash(key),
            UserId = UserId(ticket.Principal),
            IssuedAt = ticket.Properties.IssuedUtc!.Value,
            ExpiresAt = ticket.Properties.ExpiresUtc!.Value,
        });
        await db.SaveChangesAsync(ct);
        return key;
    }

    public async Task<AuthenticationTicket?> RetrieveAsync(string key, HttpContext http, CancellationToken ct)
    {
        var hash = Hash(key);
        var session = await Db(http).Sessions.AsNoTracking().Include(s => s.User).SingleOrDefaultAsync(s => s.KeyHash == hash, ct);
        if (session is null || !http.RequestServices.GetRequiredService<AllowedUsers>().Includes(session.User.GitHubId)) return null;

        const string scheme = CookieAuthenticationDefaults.AuthenticationScheme;
        var principal = new ClaimsPrincipal(new ClaimsIdentity(GitHubLogin.ClaimsFor(session.User), scheme));
        return new AuthenticationTicket(principal, new AuthenticationProperties
        {
            IssuedUtc = session.IssuedAt,
            ExpiresUtc = session.ExpiresAt,
            IsPersistent = true,
        }, scheme);
    }

    /// <summary>Extends a session in use. Never hands it to a different user, whoever's cookie the browser had before.</summary>
    public Task RenewAsync(string key, AuthenticationTicket ticket, HttpContext http, CancellationToken ct)
    {
        var (hash, userId) = (Hash(key), UserId(ticket.Principal));
        var (issued, expires) = (ticket.Properties.IssuedUtc!.Value, ticket.Properties.ExpiresUtc!.Value);
        return Db(http).Sessions
            .Where(s => s.KeyHash == hash && s.UserId == userId)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.IssuedAt, issued).SetProperty(s => s.ExpiresAt, expires), ct);
    }

    public Task RemoveAsync(string key, HttpContext http, CancellationToken ct)
    {
        var hash = Hash(key);
        return Db(http).Sessions.Where(s => s.KeyHash == hash).ExecuteDeleteAsync(ct);
    }

    public static Guid UserId(ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static AppDbContext Db(HttpContext http) => http.RequestServices.GetRequiredService<AppDbContext>();
    private static byte[] Hash(string key) => SHA256.HashData(Encoding.UTF8.GetBytes(key));

    // The cookie handler always calls the versions above, which come with the request.
    public Task<string> StoreAsync(AuthenticationTicket ticket) => throw new NotSupportedException();
    public Task<AuthenticationTicket?> RetrieveAsync(string key) => throw new NotSupportedException();
    public Task RenewAsync(string key, AuthenticationTicket ticket) => throw new NotSupportedException();
    public Task RemoveAsync(string key) => throw new NotSupportedException();
}
