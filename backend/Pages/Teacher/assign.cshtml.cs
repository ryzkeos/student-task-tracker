using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class AssignModel(AppDbContext db, TaskService tasks, AppClock clock, ActivityLogger logger, FileService files) : PageModel
{
    [BindProperty]
    public AssignInput Input { get; set; } = new();

    [BindProperty]
    public IFormFile? Attachment { get; set; }

    public List<SelectListItem> TargetOptions { get; private set; } = new();
    public List<SelectListItem> TypeOptions { get; } = SelectOptions.FromEnum<WorkType>();
    public List<SelectListItem> PriorityOptions { get; } = SelectOptions.FromEnum<WorkPriority>();
    public int StudentCount { get; private set; }
    public bool IsAdmin => User.IsAdmin();

    public class AssignInput
    {
        [Required(ErrorMessage = "Pick who receives this task.")]
        public string? Target { get; set; }

        [Required(ErrorMessage = "Enter a title.")]
        [StringLength(160, ErrorMessage = "Use 160 characters or less.")]
        public string Title { get; set; } = "";

        [StringLength(2000, ErrorMessage = "Use 2000 characters or less.")]
        public string? Description { get; set; }

        [StringLength(500, ErrorMessage = "Use 500 characters or less.")]
        public string? LinkUrl { get; set; }

        public WorkType Type { get; set; } = WorkType.Assignment;
        public WorkPriority Priority { get; set; } = WorkPriority.Medium;

        [Required(ErrorMessage = "Pick a due date and time.")]
        public DateTime? DueLocal { get; set; }

        [Range(0, 100000, ErrorMessage = "Enter a score of 0 or more.")]
        public double? MaxScore { get; set; }
    }

    private enum TargetKind
    {
        Class,
        Section,
        AllTeachers,
        Teacher
    }

    private record Target(TargetKind Kind, int? SubjectId, int? SectionId, int? UserId);

    private static Target? ParseTarget(string? value)
    {
        var parts = (value ?? "").Split(':');
        switch (parts[0])
        {
            case "class" when parts.Length == 3 && int.TryParse(parts[1], out var subject) && int.TryParse(parts[2], out var section):
                return new Target(TargetKind.Class, subject, section == 0 ? null : section, null);
            case "section" when parts.Length == 2 && int.TryParse(parts[1], out var onlySection):
                return new Target(TargetKind.Section, null, onlySection, null);
            case "teachers" when parts.Length == 1:
                return new Target(TargetKind.AllTeachers, null, null, null);
            case "teacher" when parts.Length == 2 && int.TryParse(parts[1], out var teacher):
                return new Target(TargetKind.Teacher, null, null, teacher);
            default:
                return null;
        }
    }

    public async Task OnGetAsync()
    {
        await LoadOptionsAsync();
        Input.DueLocal = clock.TodayLocal.AddDays(7).AddHours(23).AddMinutes(59);
    }

    [RequestSizeLimit(12 * 1024 * 1024)]
    public async Task<IActionResult> OnPostAsync()
    {
        await LoadOptionsAsync();
        var target = Input.Target is null || TargetOptions.All(o => o.Value != Input.Target) ? null : ParseTarget(Input.Target);
        if (target is null) ModelState.AddModelError("Input.Target", "Pick one of the choices in the list.");
        if (!string.IsNullOrWhiteSpace(Input.LinkUrl) && PageHelpers.SafeUrl(Input.LinkUrl) is null)
            ModelState.AddModelError("Input.LinkUrl", "Enter a valid web link.");
        if (!ModelState.IsValid || target is null) return Page();

        var toTeachers = target.Kind is TargetKind.AllTeachers or TargetKind.Teacher;
        List<int> recipients;
        if (toTeachers)
        {
            recipients = await db.Users.AsNoTracking()
                .Where(u => u.Role == UserRole.Teacher && u.IsActive && (target.UserId == null || u.Id == target.UserId))
                .Select(u => u.Id).ToListAsync();
        }
        else
        {
            recipients = await tasks.StudentIdsAsync(target.SubjectId, target.SectionId);
        }
        if (recipients.Count == 0)
        {
            ModelState.AddModelError("Input.Target", toTeachers ? "No active teachers match this choice." : "No students are enrolled in this class yet.");
            return Page();
        }

        var now = clock.NowUtc;
        var due = clock.ToUtc(Input.DueLocal!.Value);
        var senderId = User.Id();
        var title = Input.Title.Trim();
        var since = now.AddMinutes(-5);
        if (await db.ClassAssignments.AnyAsync(a => a.AssignedById == senderId && a.SubjectId == target.SubjectId
                && a.SectionId == target.SectionId && a.TargetUserId == target.UserId
                && a.Title.ToLower() == title.ToLower() && a.DueAtUtc == due && a.CreatedAtUtc >= since))
        {
            ModelState.AddModelError("Input.Title", "This task was just sent. Wait a few minutes to send it again.");
            return Page();
        }

        string? storedName = null, originalName = null;
        long storedSize = 0;
        if (Attachment is { Length: > 0 })
        {
            var saved = await files.SaveAsync(Attachment);
            if (saved.Error is not null)
            {
                ModelState.AddModelError("Attachment", saved.Error);
                return Page();
            }
            storedName = saved.StoredName;
            originalName = saved.OriginalName;
            storedSize = saved.Size;
        }

        var assignment = new ClassAssignment
        {
            SubjectId = target.SubjectId,
            SectionId = target.SectionId,
            TargetUserId = target.UserId,
            AssignedById = senderId,
            Origin = User.IsAdmin() ? TaskOrigin.Admin : TaskOrigin.Teacher,
            Audience = toTeachers ? AssignAudience.Teachers : AssignAudience.Students,
            Title = title,
            Description = PageHelpers.Clean(Input.Description),
            LinkUrl = PageHelpers.SafeUrl(Input.LinkUrl),
            Type = Input.Type,
            Priority = Input.Priority,
            DueAtUtc = due,
            MaxScore = toTeachers ? null : Input.MaxScore,
            CreatedAtUtc = now
        };
        db.ClassAssignments.Add(assignment);
        foreach (var ownerId in recipients) db.Tasks.Add(TaskService.ForRecipient(assignment, ownerId, now));
        if (storedName is not null)
            db.FileAttachments.Add(new FileAttachment { ClassAssignment = assignment, UploadedById = senderId, StoredName = storedName, OriginalName = originalName!, Size = storedSize, CreatedAtUtc = now });
        try
        {
            await db.SaveChangesAsync();
        }
        catch
        {
            files.Delete(storedName);
            throw;
        }

        var noun = toTeachers ? (recipients.Count == 1 ? "teacher" : "teachers") : (recipients.Count == 1 ? "student" : "students");
        await logger.LogAsync(senderId, "Assign", "Assignment", assignment.Id, $"{assignment.Title} to {recipients.Count} {noun}");
        TempData["toast"] = $"Task sent to {recipients.Count} {noun}.";
        return LocalRedirect("/teacher/assign");
    }

    private async Task LoadOptionsAsync()
    {
        TargetOptions = new() { new SelectListItem("Select Recipients", "") };

        if (!User.IsAdmin())
        {
            var loads = await tasks.LoadsForAsync(User.Id());
            TargetOptions.AddRange(loads.Select(l => new SelectListItem(TaskService.LoadLabel(l), $"class:{l.SubjectId}:{l.SectionId}")));
            var students = new HashSet<int>();
            foreach (var load in loads) students.UnionWith(await tasks.StudentIdsAsync(load.SubjectId, load.SectionId));
            StudentCount = students.Count;
            return;
        }

        TargetOptions.Add(new SelectListItem("All Teachers", "teachers"));
        var teachers = await db.Users.AsNoTracking().Where(u => u.Role == UserRole.Teacher && u.IsActive)
            .OrderBy(u => u.LastName).ThenBy(u => u.FirstName).ToListAsync();
        TargetOptions.AddRange(teachers.Select(t => new SelectListItem($"Teacher {t.LastName}, {t.FirstName}", $"teacher:{t.Id}")));

        var sections = await db.Sections.AsNoTracking().Include(s => s.Program)
            .OrderBy(s => s.Program!.Code).ThenBy(s => s.YearLevel).ThenBy(s => s.Name).ToListAsync();
        TargetOptions.AddRange(sections.Select(s => new SelectListItem($"All Students, {PageHelpers.SectionLabel(s)}", $"section:{s.Id}")));

        var subjects = await db.Subjects.AsNoTracking().OrderBy(s => s.Code).ToListAsync();
        TargetOptions.AddRange(subjects.Select(s => new SelectListItem($"{s.Code} {s.Name} (All Sections)", $"class:{s.Id}:0")));

        var allLoads = await db.TeachingLoads.AsNoTracking().Include(l => l.Subject).Include(l => l.Section).ThenInclude(s => s!.Program)
            .OrderBy(l => l.Subject!.Code).ThenBy(l => l.Section!.YearLevel).ThenBy(l => l.Section!.Name).ToListAsync();
        var seen = new HashSet<string>();
        foreach (var load in allLoads)
        {
            var value = $"class:{load.SubjectId}:{load.SectionId}";
            if (seen.Add(value)) TargetOptions.Add(new SelectListItem(TaskService.LoadLabel(load), value));
        }

        StudentCount = await db.Users.AsNoTracking().CountAsync(u => u.Role == UserRole.Student && u.IsActive);
    }
}
