using Esraa.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace Esraa.Api.Data;

// Creates the first Admin from configuration (Admin:Username / Admin:Email / Admin:Password) if none exists
public static class AdminBootstrap
{
    public static async Task EnsureAsync(AppDbContext db, IConfiguration cfg)
    {
        var pw = cfg["Admin:Password"];
        if (string.IsNullOrWhiteSpace(pw) || await db.Users.AnyAsync(u => u.Role == "Admin")) return;
        db.Users.Add(new User
        {
            Username = cfg["Admin:Username"] ?? "admin",
            Email = cfg["Admin:Email"] ?? "admin@esraa.local",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(pw),
            Role = "Admin"
        });
        await db.SaveChangesAsync();
    }
}
