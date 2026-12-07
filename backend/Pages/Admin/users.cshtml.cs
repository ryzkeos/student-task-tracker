using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class UsersModel(AppDbContext db, PasswordService passwords, ActivityLogger logger, FileService files) : PageModel
{
    public const int PageSize = 20;

    [BindProperty(SupportsGet = true)]
    public UserFilter Filter { get; set; } = new();

    public class UserFilter
    {
        public string? Q { get; set; }
        public string? Role { get; set; }
        public int PageNumber { get; set; } = 1;
    }

    public List<AppUser> Items { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public List<SelectListItem> RoleOptions { get; } = SelectOptions.FromEnum<UserRole>(true, "Any Role");
    public bool HasFilters => !string.IsNullOrWhiteSpace(Filter.Q) || !string.IsNullOrEmpty(Filter.Role);

    public async Task OnGetAsync()
    {
        var query = db.Users.AsNoTracking().Include(u => u.Profile).AsQueryable();
        var q = Filter.Q?.Trim();
        if (!string.IsNullOrEmpty(q))
            query = query.Where(u => EF.Functions.Like(u.Email, $"%{q}%") || EF.Functions.Like(u.FirstName, $"%{q}%")
                || EF.Functions.Like(u.LastName, $"%{q}%") || (u.Profile != null && EF.Functions.Like(u.Profile.SchoolNumber, $"%{q}%")));
        if (Enum.TryParse<UserRole>(Filter.Role, out var role)) query = query.Where(u => u.Role == role);

        TotalCount = await query.CountAsync();
        Filter.PageNumber = Math.Clamp(Filter.PageNumber, 1, TotalPages);
        Items = await query.OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
            .Skip((Filter.PageNumber - 1) * PageSize).Take(PageSize).ToListAsync();
    }

    public async Task<IActionResult> OnPostRoleAsync(int id, UserRole role)
    {
        if (!Enum.IsDefined(role)) return Fail("Pick a valid role.");
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return Fail("That user was not found.");
        if (user.Id == User.Id()) return Fail("You cannot change your own role.");
        if (user.Role == UserRole.Admin && role != UserRole.Admin && await db.Users.CountAsync(u => u.Role == UserRole.Admin && u.IsActive) <= 1)
            return Fail("Keep at least one active admin.");

        if (user.Role == role)
        {
            TempData["toast"] = "Role updated.";
            return LocalRedirect(PageHelpers.BackTo(Request, "/admin/users"));
        }

        var released = 0;
        List<string> stored;
        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            if (user.Role == UserRole.Teacher) released = await ReleaseSubjectsAsync(id);
            stored = await ClearRoleDataAsync(id, user.Role);
            user.Role = role;
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        foreach (var name in stored) files.Delete(name);
        await logger.LogAsync(User.Id(), "ChangeRole", "User", id, role.ToString());
        TempData["toast"] = released > 0 ? $"Role updated. {released} subjects now have no teacher." : "Role updated.";
        return LocalRedirect(PageHelpers.BackTo(Request, "/admin/users"));
    }

    public async Task<IActionResult> OnPostActiveAsync(int id, bool active)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return Fail("That user was not found.");
        if (user.Id == User.Id()) return Fail("You cannot turn off your own account.");
        if (!active && user.Role == UserRole.Admin && await db.Users.CountAsync(u => u.Role == UserRole.Admin && u.IsActive) <= 1)
            return Fail("Keep at least one active admin.");

        var released = !active && user.Role == UserRole.Teacher ? await ReleaseSubjectsAsync(id) : 0;
        user.IsActive = active;
        await db.SaveChangesAsync();
        await logger.LogAsync(User.Id(), active ? "Activate" : "Deactivate", "User", id);
        TempData["toast"] = active ? "Account turned on."
            : released > 0 ? $"Account turned off. {released} subjects now have no teacher." : "Account turned off.";
        return LocalRedirect(PageHelpers.BackTo(Request, "/admin/users"));
    }

    public async Task<IActionResult> OnPostResetPasswordAsync(int id)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return Fail("That user was not found.");
        if (user.Id == User.Id()) return Fail("Change your own password on the profile page.");

        var temp = PasswordService.Generate();
        user.PasswordHash = passwords.Hash(temp);
        await db.SaveChangesAsync();
        await logger.LogAsync(User.Id(), "ResetPassword", "User", id);
        TempData["toast"] = $"Temporary password for {user.Email}: {temp}";
        return LocalRedirect(PageHelpers.BackTo(Request, "/admin/users"));
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return Fail("That user was not found.");
        if (user.Id == User.Id()) return Fail("You cannot delete your own account.");
        if (user.Role == UserRole.Admin && await db.Users.CountAsync(u => u.Role == UserRole.Admin) <= 1)
            return Fail("Keep at least one admin.");

        var stored = await db.FileAttachments.AsNoTracking()
            .Where(f => f.TaskId != null && db.Tasks.Any(t => t.Id == f.TaskId && t.OwnerId == id))
            .Select(f => f.StoredName).ToListAsync();
        db.Users.Remove(user);
        await db.SaveChangesAsync();
        foreach (var name in stored) files.Delete(name);
        await logger.LogAsync(User.Id(), "Delete", "User", id, user.Email);
        TempData["toast"] = "User deleted.";
        return LocalRedirect(PageHelpers.BackTo(Request, "/admin/users"));
    }

    private async Task<List<string>> ClearRoleDataAsync(int userId, UserRole previous)
    {
        var stored = await db.FileAttachments.AsNoTracking()
            .Where(f => f.TaskId != null && db.Tasks.Any(t => t.Id == f.TaskId && t.OwnerId == userId && t.ClassAssignmentId != null && t.Score == null))
            .Select(f => f.StoredName).ToListAsync();
        await db.Tasks.Where(t => t.OwnerId == userId && t.ClassAssignmentId != null && t.Score == null).ExecuteDeleteAsync();
        if (previous != UserRole.Student) return stored;
        await db.Enrollments.Where(e => e.StudentId == userId).ExecuteDeleteAsync();
        await db.Profiles.Where(p => p.UserId == userId).ExecuteUpdateAsync(s => s
            .SetProperty(p => p.SectionId, (int?)null)
            .SetProperty(p => p.ProgramId, (int?)null)
            .SetProperty(p => p.YearLevel, (int?)null));
        return stored;
    }

    private async Task<int> ReleaseSubjectsAsync(int teacherId)
    {
        await db.TeachingLoads.Where(l => l.TeacherId == teacherId).ExecuteDeleteAsync();
        return await db.Subjects.Where(s => s.TeacherId == teacherId).ExecuteUpdateAsync(s => s.SetProperty(x => x.TeacherId, (int?)null));
    }

    private IActionResult Fail(string message)
    {
        TempData["toast_kind"] = "error";
        TempData["toast"] = message;
        return LocalRedirect(PageHelpers.BackTo(Request, "/admin/users"));
    }

    public static string PagerQuery(UserFilter filter, int page) =>
        $"?Filter.PageNumber={page}&Filter.Q={Uri.EscapeDataString(filter.Q ?? "")}&Filter.Role={filter.Role}";
}
