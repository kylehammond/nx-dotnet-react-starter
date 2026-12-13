using Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Auth;

public static class AuthDbContextExtensions
{
    public static DbSet<User> Users(this AppDbContext db) => db.Set<User>();
}
