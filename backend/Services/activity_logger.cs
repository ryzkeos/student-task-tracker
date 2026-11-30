using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;

namespace StudentTaskTracker.Services;

public class ActivityLogger(AppDbContext db)
{
    public async Task LogAsync(int? userId, string action, string entityType, int? entityId = null, string? details = null)
    {
        db.ActivityLogs.Add(new ActivityLog
        {
            UserId = userId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Details = details is { Length: > 500 } ? details[..500] : details,
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }
}
