using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Data;

public static class SeedData
{
    public static void Run(AppDbContext db, PasswordService passwords, IConfiguration config, ILogger logger)
    {
        EnsureAdmin(db, passwords, config, logger);
    }

    public static bool EnsureAdmin(AppDbContext db, PasswordService passwords, IConfiguration config, ILogger logger)
    {
        if (db.Users.Any(u => u.Role == UserRole.Admin)) return false;

        var email = (config["Seed:AdminEmail"] ?? "admin@local.com").Trim().ToLowerInvariant();
        var password = config["Seed:AdminPassword"];
        var generated = string.IsNullOrWhiteSpace(password);
        if (generated) password = PasswordService.Generate();

        db.Users.Add(new AppUser
        {
            Email = email,
            PasswordHash = passwords.Hash(password!),
            FirstName = "John",
            LastName = "Ruenz",
            Role = UserRole.Admin,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow,
            Profile = new UserProfile { SchoolNumber = "ADMIN-001", Department = "Administration" }
        });
        db.SaveChanges();

        if (generated)
        {
            logger.LogWarning("First admin created. Email: {Email} Password: {Password} (shown once, change it after login)", email, password);
        }
        else
        {
            logger.LogInformation("First admin created with email {Email}.", email);
        }
        return true;
    }
}
