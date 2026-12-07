using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class TaskListModel(AppDbContext db, TaskService tasks, ActivityLogger logger) : PageModel
{
    public const int PageSize = 20;

    [BindProperty(SupportsGet = true)]
    public TaskFilter Filter { get; set; } = new();

    public class TaskFilter
    {
        public string? Q { get; set; }
        public string? Status { get; set; }
        public int? SubjectId { get; set; }
        public string? Type { get; set; }
        public string? Source { get; set; }
        public string? Sort { get; set; }
        public int PageNumber { get; set; } = 1;
    }

    public List<TaskItem> Items { get; private set; } = new();
    public int TotalCount { get; private set; }
    public bool HasFilters => !string.IsNullOrWhiteSpace(Filter.Q) || !string.IsNullOrEmpty(Filter.Status)
        || Filter.SubjectId is not null || !string.IsNullOrEmpty(Filter.Type) || !string.IsNullOrEmpty(Filter.Source);
    public List<SelectListItem> StatusOptions { get; } = SelectOptions.FromEnum<WorkStatus>(true, "Any Status");
    public List<SelectListItem> TypeOptions { get; } = SelectOptions.FromEnum<WorkType>(true, "Any Type");
    public List<SelectListItem> SubjectOptions { get; private set; } = new();
    public List<SelectListItem> SourceOptions { get; } = new()
    {
        new("Any Source", ""),
        new("My Own Tasks", "Personal"),
        new("From Teachers", "Teacher"),
        new("From Admin", "Admin")
    };
    public List<SelectListItem> SortOptions { get; } = new()
    {
        new("Due Soonest", "due"),
        new("Due Latest", "due_desc"),
        new("Priority", "priority"),
        new("Newest", "new")
    };

    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));

    public async Task OnGetAsync()
    {
        var userId = User.Id();
        var subjects = await db.Subjects.AsNoTracking()
            .Where(s => db.Tasks.Any(t => t.OwnerId == userId && t.SubjectId == s.Id) || s.Enrollments.Any(e => e.StudentId == userId) || s.TeacherId == userId)
            .OrderBy(s => s.Code).ToListAsync();
        SubjectOptions = new() { new SelectListItem("Any Subject", "") };
        SubjectOptions.AddRange(subjects.Select(s => new SelectListItem($"{s.Code} {s.Name}", s.Id.ToString())));

        var query = db.Tasks.AsNoTracking().Include(t => t.Subject).Where(t => t.OwnerId == userId);

        var q = Filter.Q?.Trim();
        if (!string.IsNullOrEmpty(q)) query = query.Where(t => EF.Functions.Like(t.Title, $"%{q}%") || (t.Description != null && EF.Functions.Like(t.Description, $"%{q}%")));
        if (Enum.TryParse<WorkStatus>(Filter.Status, out var status)) query = query.Where(t => t.Status == status);
        if (Enum.TryParse<WorkType>(Filter.Type, out var type)) query = query.Where(t => t.Type == type);
        if (Enum.TryParse<TaskOrigin>(Filter.Source, out var source) && Enum.IsDefined(source)) query = query.Where(t => t.Origin == source);
        if (Filter.SubjectId is not null) query = query.Where(t => t.SubjectId == Filter.SubjectId);

        TotalCount = await query.CountAsync();
        Filter.PageNumber = Math.Clamp(Filter.PageNumber, 1, TotalPages);

        query = Filter.Sort switch
        {
            "due_desc" => query.OrderByDescending(t => t.DueAtUtc),
            "priority" => query.OrderByDescending(t => t.Priority == WorkPriority.High).ThenByDescending(t => t.Priority == WorkPriority.Medium).ThenBy(t => t.DueAtUtc),
            "new" => query.OrderByDescending(t => t.CreatedAtUtc),
            _ => query.OrderBy(t => t.Status == WorkStatus.Done).ThenBy(t => t.Origin == TaskOrigin.Personal ? 0 : t.Origin == TaskOrigin.Teacher ? 1 : 2).ThenBy(t => t.DueAtUtc)
        };

        Items = await query.Skip((Filter.PageNumber - 1) * PageSize).Take(PageSize).ToListAsync();
    }

    public async Task<IActionResult> OnPostSetStatusAsync(int id, WorkStatus status)
    {
        var result = await tasks.SetStatusAsync(User.Id(), id, status);
        if (result != StatusResult.Ok) TempData["toast_kind"] = "error";
        TempData["toast"] = result switch
        {
            StatusResult.Ok => status == WorkStatus.Done ? "Task marked done." : "Task updated.",
            StatusResult.Locked => "This task was graded, so its status is locked.",
            _ => "That task was not found."
        };
        return LocalRedirect(PageHelpers.BackTo(Request, "/tasks"));
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id && t.OwnerId == User.Id());
        if (task is null)
        {
            TempData["toast_kind"] = "error";
            TempData["toast"] = "That task was not found.";
        }
        else if (!CanDelete(task))
        {
            TempData["toast_kind"] = "error";
            TempData["toast"] = "Assigned tasks cannot be deleted. Ask the sender to cancel the assignment.";
        }
        else
        {
            db.Tasks.Remove(task);
            await db.SaveChangesAsync();
            await logger.LogAsync(User.Id(), "Delete", "Task", id, task.Title);
            TempData["toast"] = "Task deleted.";
        }
        return LocalRedirect(PageHelpers.BackTo(Request, "/tasks"));
    }

    public static bool CanDelete(TaskItem task) => task.Origin == TaskOrigin.Personal || task.ClassAssignmentId is null;

    public static string OriginLabel(TaskOrigin origin) => origin switch
    {
        TaskOrigin.Teacher => "Teacher",
        TaskOrigin.Admin => "Admin",
        _ => "Mine"
    };

    public static string OriginKind(TaskOrigin origin) => origin switch
    {
        TaskOrigin.Teacher => "info",
        TaskOrigin.Admin => "warning",
        _ => "neutral"
    };

    public static string StatusKind(WorkStatus status) => status switch
    {
        WorkStatus.Done => "success",
        WorkStatus.InProgress => "info",
        _ => "neutral"
    };

    public static string StatusIcon(WorkStatus status) => status switch
    {
        WorkStatus.Done => "check",
        WorkStatus.InProgress => "clock",
        _ => "circle"
    };

    public static string PriorityKind(WorkPriority priority) => priority switch
    {
        WorkPriority.High => "error",
        WorkPriority.Medium => "warning",
        _ => "neutral"
    };

    public static string PagerQuery(TaskFilter filter, int page) =>
        $"?Filter.PageNumber={page}&Filter.Q={Uri.EscapeDataString(filter.Q ?? "")}&Filter.Status={filter.Status}&Filter.Type={filter.Type}&Filter.Source={filter.Source}&Filter.SubjectId={filter.SubjectId}&Filter.Sort={filter.Sort}";
}
