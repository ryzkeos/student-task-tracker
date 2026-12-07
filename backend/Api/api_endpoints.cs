using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Api;

public record StatusChange(WorkStatus Status);

public static class ApiEndpoints
{
    public static void MapApiEndpoints(this WebApplication app)
    {
        app.MapGet("/api/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

        var api = app.MapGroup("/api").RequireAuthorization().RequireCors("open");

        api.MapGet("/me", (HttpContext http) => Results.Ok(new
        {
            id = http.User.Id(),
            name = http.User.DisplayName(),
            role = http.User.Role().ToString()
        }));

        api.MapGet("/summary", async (HttpContext http, TaskService tasks) =>
            Results.Ok(await tasks.GetSummaryAsync(http.User.Id())));

        api.MapGet("/tasks", async (HttpContext http, AppDbContext db, string? status, int? subjectId) =>
        {
            var userId = http.User.Id();
            var query = db.Tasks.AsNoTracking().Where(t => t.OwnerId == userId);
            if (Enum.TryParse<WorkStatus>(status, true, out var parsed)) query = query.Where(t => t.Status == parsed);
            if (subjectId is not null) query = query.Where(t => t.SubjectId == subjectId);

            var rows = await query.OrderBy(t => t.DueAtUtc).Take(500)
                .Select(t => new
                {
                    t.Id,
                    t.Title,
                    t.Description,
                    type = t.Type.ToString(),
                    priority = t.Priority.ToString(),
                    origin = t.Origin.ToString(),
                    status = t.Status.ToString(),
                    t.DueAtUtc,
                    t.SubjectId,
                    subjectCode = t.Subject != null ? t.Subject.Code : null
                }).ToListAsync();
            return Results.Ok(rows);
        });

        api.MapPatch("/tasks/{id:int}/status", async (int id, StatusChange body, HttpContext http, TaskService tasks) =>
        {
            if (!Enum.IsDefined(body.Status)) return Results.BadRequest();
            return await tasks.SetStatusAsync(http.User.Id(), id, body.Status) switch
            {
                StatusResult.Ok => Results.NoContent(),
                StatusResult.Locked => Results.Conflict(),
                _ => Results.NotFound()
            };
        });

        api.MapGet("/subjects", async (HttpContext http, TaskService tasks) =>
        {
            var rows = await tasks.SubjectsForAsync(http.User.Id(), http.User.Role());
            return Results.Ok(rows.Select(s => new { s.Id, s.Code, s.Name, s.Units, s.Color }));
        });
    }
}
