using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class ProfileModel(AppDbContext db, PasswordService passwords, ActivityLogger logger, AvatarService avatars, TaskService tasks) : PageModel
{
    [BindProperty]
    public ProfileInput Input { get; set; } = new();

    [BindProperty]
    public PasswordInput Password { get; set; } = new();

    public string Email { get; private set; } = "";
    public string RoleName { get; private set; } = "";
    public List<SelectListItem> Programs { get; private set; } = new();
    public List<SelectListItem> Sections { get; private set; } = new();
    public List<SelectListItem> Years { get; private set; } = new();
    public bool IsStudent => User.Role() == UserRole.Student;
    public string? AvatarUrl { get; private set; }
    public string? AvatarName { get; private set; }
    public string AvatarSizeText { get; private set; } = "";
    public string? AvatarPath { get; private set; }

    public record ClassRow(string Subject, string Section, string Teachers);
    public record TeachingRow(string Section, string Subjects, int Students);
    public record StatRow(string Label, int Count);

    public string RoleNote { get; private set; } = "";
    public string? ProgramName { get; private set; }
    public string? SectionName { get; private set; }
    public int? YearLevelValue { get; private set; }
    public List<ClassRow> Classes { get; private set; } = new();
    public List<TeachingRow> Teaching { get; private set; } = new();
    public List<StatRow> AdminStats { get; private set; } = new();

    public class ProfileInput
    {
        [Required(ErrorMessage = "Enter your first name.")]
        [StringLength(60, ErrorMessage = "Use 60 characters or less.")]
        public string FirstName { get; set; } = "";

        [StringLength(60, ErrorMessage = "Use 60 characters or less.")]
        public string? MiddleName { get; set; }

        [Required(ErrorMessage = "Enter your last name.")]
        [StringLength(60, ErrorMessage = "Use 60 characters or less.")]
        public string LastName { get; set; } = "";

        [Required(ErrorMessage = "Enter your school number.")]
        [StringLength(30, ErrorMessage = "Use 30 characters or less.")]
        public string SchoolNumber { get; set; } = "";

        [StringLength(30, ErrorMessage = "Use 30 characters or less.")]
        public string? Phone { get; set; }

        [StringLength(80, ErrorMessage = "Use 80 characters or less.")]
        public string? Department { get; set; }

        public int? ProgramId { get; set; }
        public int? SectionId { get; set; }

        [Range(1, 6, ErrorMessage = "Pick a year from 1 to 6.")]
        public int? YearLevel { get; set; }
    }

    public class PasswordInput
    {
        [Required(ErrorMessage = "Enter your current password.")]
        public string Current { get; set; } = "";

        [Required(ErrorMessage = "Enter a new password.")]
        public string New { get; set; } = "";

        [Required(ErrorMessage = "Confirm the new password.")]
        [Compare(nameof(New), ErrorMessage = "Passwords do not match.")]
        public string Confirm { get; set; } = "";
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await LoadUserAsync();
        if (user is null) return NotFound();
        Input = new ProfileInput
        {
            FirstName = user.FirstName,
            MiddleName = user.MiddleName,
            LastName = user.LastName,
            SchoolNumber = user.Profile?.SchoolNumber ?? "",
            Phone = user.Profile?.Phone,
            Department = user.Profile?.Department,
            ProgramId = user.Profile?.ProgramId,
            SectionId = user.Profile?.SectionId,
            YearLevel = user.Profile?.YearLevel
        };
        await LoadOptionsAsync(user);
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        KeepOnly("Input");

        var user = await LoadUserAsync();
        if (user is null) return NotFound();
        await LoadOptionsAsync(user);

        var number = Input.SchoolNumber.Trim();
        if (await db.Profiles.AnyAsync(p => p.SchoolNumber == number && p.UserId != user.Id))
            ModelState.AddModelError("Input.SchoolNumber", "This number is already registered.");
        if (Input.ProgramId is not null && !await db.Programs.AnyAsync(p => p.Id == Input.ProgramId))
            ModelState.AddModelError("Input.ProgramId", "Pick a program from the list.");
        if (Input.SectionId is not null && !await db.Sections.AnyAsync(s => s.Id == Input.SectionId))
            ModelState.AddModelError("Input.SectionId", "Pick a section from the list.");
        if (IsStudent) await CheckSectionAsync("Input");
        if (!ModelState.IsValid)
        {
            TempData["toast_kind"] = "error";
            TempData["toast"] = "Profile not saved. Check the fields and try again.";
            return Page();
        }

        user.FirstName = Input.FirstName.Trim();
        user.MiddleName = PageHelpers.Clean(Input.MiddleName);
        user.LastName = Input.LastName.Trim();
        user.Profile ??= new UserProfile { UserId = user.Id };
        user.Profile.SchoolNumber = number;
        user.Profile.Phone = PageHelpers.Clean(Input.Phone);
        user.Profile.Department = PageHelpers.Clean(Input.Department);
        var classChanged = IsStudent && (user.Profile.ProgramId != Input.ProgramId || user.Profile.SectionId != Input.SectionId || user.Profile.YearLevel != Input.YearLevel);
        if (IsStudent)
        {
            user.Profile.ProgramId = Input.ProgramId;
            user.Profile.SectionId = Input.SectionId;
            user.Profile.YearLevel = Input.YearLevel;
        }
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            TempData["toast_kind"] = "error";
            TempData["toast"] = "The profile could not be saved. Try again.";
            return Page();
        }
        await logger.LogAsync(user.Id, "Update", "Profile", user.Id);

        var toast = "Profile saved.";
        if (classChanged)
        {
            var (added, removed) = await tasks.SyncStudentAsync(user.Id);
            toast = $"Profile saved. Class tasks updated: {added} added, {removed} removed.";
        }

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, UserClaims.Build(user));
        TempData["toast"] = toast;
        return LocalRedirect("/profile");
    }

    public async Task<IActionResult> OnPostPasswordAsync()
    {
        KeepOnly("Password");

        var user = await LoadUserAsync();
        if (user is null) return NotFound();
        await LoadOptionsAsync(user);
        Input = new ProfileInput
        {
            FirstName = user.FirstName,
            MiddleName = user.MiddleName,
            LastName = user.LastName,
            SchoolNumber = user.Profile?.SchoolNumber ?? "",
            Phone = user.Profile?.Phone,
            Department = user.Profile?.Department,
            ProgramId = user.Profile?.ProgramId,
            SectionId = user.Profile?.SectionId,
            YearLevel = user.Profile?.YearLevel
        };

        if (!string.IsNullOrEmpty(Password.Current) && !passwords.Verify(Password.Current, user.PasswordHash))
            ModelState.AddModelError("Password.Current", "Current password is incorrect.");
        var rule = PasswordService.Validate(Password.New);
        if (rule is not null) ModelState.AddModelError("Password.New", rule);
        if (!ModelState.IsValid) return Page();

        user.PasswordHash = passwords.Hash(Password.New);
        await db.SaveChangesAsync();
        await logger.LogAsync(user.Id, "ChangePassword", "User", user.Id);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, UserClaims.Build(user));
        TempData["toast"] = "Password changed.";
        return LocalRedirect("/profile");
    }

    [RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> OnPostAvatarAsync(IFormFile? avatar)
    {
        var user = await LoadUserAsync();
        if (user is null) return NotFound();

        var (error, fileName) = await avatars.SaveAsync(avatar);
        if (error is not null)
        {
            TempData["toast_kind"] = "error";
            TempData["toast"] = error;
            return LocalRedirect("/profile");
        }

        var previous = user.Profile?.AvatarFileName;
        user.Profile ??= new UserProfile { UserId = user.Id };
        user.Profile.AvatarFileName = fileName;
        user.Profile.AvatarOriginalName = AvatarService.SafeOriginalName(avatar!.FileName);
        user.Profile.AvatarSize = avatar.Length;

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            avatars.Delete(fileName);
            TempData["toast_kind"] = "error";
            TempData["toast"] = "The photo could not be saved. Try again.";
            return LocalRedirect("/profile");
        }

        avatars.Delete(previous);
        await logger.LogAsync(user.Id, "Update", "Photo", user.Id);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, UserClaims.Build(user));
        TempData["toast"] = "Photo saved.";
        return LocalRedirect("/profile");
    }

    public async Task<IActionResult> OnPostRemoveAvatarAsync()
    {
        var user = await LoadUserAsync();
        if (user?.Profile is null) return LocalRedirect("/profile");

        var previous = user.Profile.AvatarFileName;
        user.Profile.AvatarFileName = null;
        user.Profile.AvatarOriginalName = null;
        user.Profile.AvatarSize = null;
        await db.SaveChangesAsync();
        avatars.Delete(previous);
        await logger.LogAsync(user.Id, "Remove", "Photo", user.Id);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, UserClaims.Build(user));
        TempData["toast"] = "Photo removed.";
        return LocalRedirect("/profile");
    }

    private async Task CheckSectionAsync(string key)
    {
        if (Input.SectionId is null) return;
        var section = await db.Sections.AsNoTracking().FirstOrDefaultAsync(s => s.Id == Input.SectionId);
        if (section is null) return;
        if (Input.ProgramId is not null && Input.ProgramId != section.ProgramId)
            ModelState.AddModelError(key + ".SectionId", "This section belongs to a different program.");
        else if (Input.YearLevel is not null && Input.YearLevel != section.YearLevel)
            ModelState.AddModelError(key + ".SectionId", "This section belongs to a different year.");
    }

    private void KeepOnly(string owner)
    {
        var stale = ModelState.Keys.Where(k => k != owner && !k.StartsWith(owner + ".")).ToList();
        foreach (var key in stale) ModelState.Remove(key);
    }

    private Task<AppUser?> LoadUserAsync() =>
        db.Users.Include(u => u.Profile).FirstOrDefaultAsync(u => u.Id == User.Id());

    private async Task LoadOptionsAsync(AppUser user)
    {
        Email = user.Email;
        if (!string.IsNullOrEmpty(user.Profile?.AvatarFileName))
        {
            AvatarPath = $"/media/avatars/{user.Profile.AvatarFileName}";
            AvatarUrl = AvatarPath;
            AvatarName = user.Profile.AvatarOriginalName ?? "photo";
            AvatarSizeText = AvatarService.FormatSize(user.Profile.AvatarSize);
        }
        RoleName = user.Role.ToString();
        Programs = await SelectOptions.ProgramsAsync(db);
        Sections = await SelectOptions.SectionsAsync(db);
        Years = SelectOptions.Years();
        Years.Insert(0, new SelectListItem("None", ""));
        await LoadOverviewAsync(user);
    }

    private async Task LoadOverviewAsync(AppUser user)
    {
        RoleNote = user.Role switch
        {
            UserRole.Admin => "You manage users, programs, sections, terms, subjects, teaching loads and the activity log. You can send tasks to a class, a section or teachers.",
            UserRole.Teacher => "You teach the classes below and send tasks only to them. You also have your own tasks and tasks from the admin.",
            _ => "You have your own tasks, tasks from your teachers and tasks from the admin. You only get class tasks for your own section."
        };

        if (user.Role == UserRole.Student)
        {
            var profile = user.Profile;
            var sectionId = profile?.SectionId;
            var section = sectionId is null ? null
                : await db.Sections.AsNoTracking().Include(s => s.Program).FirstOrDefaultAsync(s => s.Id == sectionId);
            SectionName = section is null ? null : PageHelpers.SectionLabel(section);
            YearLevelValue = profile?.YearLevel;
            ProgramName = profile?.ProgramId is int programId
                ? await db.Programs.AsNoTracking().Where(p => p.Id == programId).Select(p => p.Name).FirstOrDefaultAsync()
                : null;

            var subjects = await db.Subjects.AsNoTracking().Include(s => s.Teacher)
                .Where(s => s.Enrollments.Any(e => e.StudentId == user.Id))
                .OrderBy(s => s.Code).ToListAsync();
            var ids = subjects.Select(s => s.Id).ToList();
            var loads = await db.TeachingLoads.AsNoTracking().Include(l => l.Teacher)
                .Where(l => ids.Contains(l.SubjectId) && l.SectionId == sectionId).ToListAsync();
            Classes = subjects.Select(s =>
            {
                var names = loads.Where(l => l.SubjectId == s.Id && l.Teacher is not null)
                    .Select(l => l.Teacher!.FullName).Distinct().ToList();
                if (names.Count == 0 && s.Teacher is not null) names.Add(s.Teacher.FullName);
                return new ClassRow($"{s.Code} {s.Name}", SectionName ?? "No Section", names.Count == 0 ? "No Teacher Yet" : string.Join(", ", names));
            }).ToList();
        }
        else if (user.Role == UserRole.Teacher)
        {
            var loads = await tasks.LoadsForAsync(user.Id);
            foreach (var group in loads.GroupBy(l => l.SectionId))
            {
                var students = new HashSet<int>();
                foreach (var load in group) students.UnionWith(await tasks.StudentIdsAsync(load.SubjectId, load.SectionId));
                var names = group.Select(l => $"{l.Subject?.Code} {l.Subject?.Name}".Trim());
                Teaching.Add(new TeachingRow(PageHelpers.SectionLabel(group.First().Section), string.Join(", ", names), students.Count));
            }
        }
        else
        {
            AdminStats = new()
            {
                new("Admins", await db.Users.CountAsync(u => u.Role == UserRole.Admin && u.IsActive)),
                new("Teachers", await db.Users.CountAsync(u => u.Role == UserRole.Teacher && u.IsActive)),
                new("Students", await db.Users.CountAsync(u => u.Role == UserRole.Student && u.IsActive)),
                new("Programs", await db.Programs.CountAsync()),
                new("Sections", await db.Sections.CountAsync()),
                new("Subjects", await db.Subjects.CountAsync())
            };
        }
    }
}
