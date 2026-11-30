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
    }
}
