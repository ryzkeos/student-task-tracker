using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Data;

public static class SeedCommands
{
    public static bool TryRun(WebApplication app, string[] args)
    {
        var command = args.FirstOrDefault()?.ToLowerInvariant();
        if (command is not ("seed" or "seed:reset" or "seed:info")) return false;

        using var scope = app.Services.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<AppDbContext>();
        var passwords = services.GetRequiredService<PasswordService>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("Seed");

        if (command == "seed:reset")
        {
            db.Database.EnsureDeleted();
            services.GetRequiredService<AvatarService>().Clear();
            Console.WriteLine("Everything was wiped: the database and the uploaded photos.");
            Console.WriteLine("Run npm run seed to create the admin again.");
            return true;
        }

        db.Database.EnsureCreated();
        SchemaUpgrade.Run(db);

        var created = SeedData.EnsureAdmin(db, passwords, app.Configuration, logger);
        var email = (app.Configuration["Seed:AdminEmail"] ?? "admin@local.com").Trim().ToLowerInvariant();
        Console.WriteLine(created
            ? $"Admin created: {email} (John Ruenz)."
            : "An admin already exists, nothing was changed.");

        if (command == "seed:info")
        {
            var summary = MockData.Load(db, passwords);
            Console.WriteLine(summary);
        }
        return true;
    }
}
