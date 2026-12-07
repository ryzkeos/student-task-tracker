using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Api;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

var builder = WebApplication.CreateBuilder(args);

var database_path = builder.Configuration["Database:Path"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "data", "student_task_tracker.db");
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(database_path))!);

builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite($"Data Source={database_path}"));
builder.Services.AddSingleton<PasswordService>();
builder.Services.AddSingleton<AppClock>();
builder.Services.AddSingleton<LoginThrottle>();
builder.Services.AddSingleton<AvatarService>();
builder.Services.AddSingleton<FileService>();
builder.Services.AddScoped<ActivityLogger>();
builder.Services.AddScoped<TaskService>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/account/login";
        options.AccessDeniedPath = "/account/denied";
        options.Cookie.Name = "stt_session";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;

        options.Events.OnRedirectToLogin = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            }
            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };

        options.Events.OnRedirectToAccessDenied = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }
            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };

        options.Events.OnValidatePrincipal = async context =>
        {
            var id = context.Principal?.Id() ?? 0;
            var role = context.Principal?.Role() ?? UserRole.Student;
            var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            var stamp = context.Principal?.FindFirst("stamp")?.Value;
            var hash = await db.Users.AsNoTracking().Where(u => u.Id == id && u.IsActive && u.Role == role)
                .Select(u => u.PasswordHash).FirstOrDefaultAsync();
            var valid = hash is not null && stamp == UserClaims.Stamp(hash);
            if (!valid)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole(nameof(UserRole.Admin)));
    options.AddPolicy("StaffOnly", policy => policy.RequireRole(nameof(UserRole.Admin), nameof(UserRole.Teacher)));
});

var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("open", policy =>
    {
        if (corsOrigins.Length == 0) return;
        policy.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
    });
});

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/");
    options.Conventions.AllowAnonymousToFolder("/Account");
    options.Conventions.AllowAnonymousToPage("/Error");
    options.Conventions.AuthorizeFolder("/Admin", "AdminOnly");
    options.Conventions.AuthorizeFolder("/Teacher", "StaffOnly");
});

var app = builder.Build();

if (SeedCommands.TryRun(app, args)) return;

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    SchemaUpgrade.Run(db);
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("Seed");
    SeedData.Run(db, scope.ServiceProvider.GetRequiredService<PasswordService>(), app.Configuration, logger);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "DENY";
    headers["Referrer-Policy"] = "same-origin";
    headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
    await next();
});

app.UseStaticFiles();
app.UseRouting();
app.UseCors("open");
app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();
app.MapApiEndpoints();
app.MapMediaEndpoints();

app.Run();
