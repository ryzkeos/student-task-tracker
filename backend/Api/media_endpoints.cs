using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Api;

public static class MediaEndpoints
{
    public static void MapMediaEndpoints(this WebApplication app)
    {
        app.MapGet("/media/avatars/{name}", (string name, AvatarService avatars, HttpContext http) =>
        {
            var path = avatars.PathFor(name);
            if (path is null || !File.Exists(path)) return Results.NotFound();
            http.Response.Headers["X-Content-Type-Options"] = "nosniff";
            http.Response.Headers.CacheControl = "private, max-age=3600";
            return Results.File(path, AvatarService.ContentType(name));
        }).RequireAuthorization();

        app.MapGet("/media/files/{id:int}", async (int id, bool? download, HttpContext http, AppDbContext db, TaskService tasks, FileService files) =>
        {
            var file = await db.FileAttachments.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id);
            if (file is null) return Results.NotFound();
            if (!await tasks.CanOpenFileAsync(file, http.User.Id(), http.User.Role())) return Results.NotFound();

            var path = files.PathFor(file.StoredName);
            if (path is null || !File.Exists(path)) return Results.NotFound();

            http.Response.Headers["X-Content-Type-Options"] = "nosniff";
            http.Response.Headers.CacheControl = "private, no-store";
            var type = FileService.ContentType(file.StoredName);
            if (FileService.IsPdf(file.StoredName) && download != true)
            {
                http.Response.Headers.ContentDisposition = $"inline; filename*=UTF-8''{Uri.EscapeDataString(file.OriginalName)}";
                return Results.File(path, type);
            }
            return Results.File(path, type, file.OriginalName);
        }).RequireAuthorization();
    }
}
