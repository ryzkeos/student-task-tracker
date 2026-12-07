using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class TaskEditModel(AppDbContext db, TaskService tasks, AppClock clock, ActivityLogger logger) : PageModel
{
    public const int MaxSubtasks = 30;

    [BindProperty]
    public TaskInput Input { get; set; } = new();

    [BindProperty]
    public PlanInput Plan { get; set; } = new();

    [BindProperty]
    public string? NewSubtask { get; set; }

    public TaskItem? Assigned { get; private set; }
    public bool IsAssigned => Assigned is not null;
    public bool CanDelete { get; private set; } = true;
    public bool StatusLocked { get; private set; }
    public int? TaskId { get; private set; }
    public string? AssignedByName { get; private set; }
    public List<SubtaskItem> Subtasks { get; private set; } = new();
    public List<SelectListItem> SubjectOptions { get; private set; } = new();
    public List<SelectListItem> TypeOptions { get; } = SelectOptions.FromEnum<WorkType>();
    public List<SelectListItem> PriorityOptions { get; } = SelectOptions.FromEnum<WorkPriority>();
    public List<SelectListItem> StatusOptions { get; } = SelectOptions.FromEnum<WorkStatus>();

    public class TaskInput
    {
        [Required(ErrorMessage = "Enter a title.")]
        [StringLength(160, ErrorMessage = "Use 160 characters or less.")]
        public string Title { get; set; } = "";

        [StringLength(2000, ErrorMessage = "Use 2000 characters or less.")]
        public string? Description { get; set; }

        [StringLength(500, ErrorMessage = "Use 500 characters or less.")]
        public string? LinkUrl { get; set; }

        public int? SubjectId { get; set; }
        public WorkType Type { get; set; } = WorkType.Assignment;
        public WorkPriority Priority { get; set; } = WorkPriority.Medium;
        public WorkStatus Status { get; set; } = WorkStatus.Todo;

        [Required(ErrorMessage = "Pick a due date and time.")]
        public DateTime? DueLocal { get; set; }

        public DateTime? ReminderLocal { get; set; }

        [Range(1, 10080, ErrorMessage = "Enter minutes from 1 to 10080.")]
        public int? EstimatedMinutes { get; set; }
    }

    public class PlanInput
    {
        public WorkStatus Status { get; set; } = WorkStatus.Todo;
        public DateTime? ReminderLocal { get; set; }

        [Range(1, 10080, ErrorMessage = "Enter minutes from 1 to 10080.")]
        public int? EstimatedMinutes { get; set; }

        [StringLength(1000, ErrorMessage = "Use 1000 characters or less.")]
        public string? Notes { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is null)
        {
            Input.DueLocal = clock.TodayLocal.AddDays(1).AddHours(23).AddMinutes(59);
            await LoadOptionsAsync(null);
            return Page();
        }

        var task = await FindAsync(id.Value);
        if (task is null) return NotFound();

        TaskId = task.Id;
        ApplyOrigin(task);
        Subtasks = task.Subtasks.OrderBy(s => s.SortOrder).ThenBy(s => s.Id).ToList();
        if (task.Origin != TaskOrigin.Personal)
        {
            Plan = PlanFor(task);
            return Page();
        }
        Input = new TaskInput
        {
            Title = task.Title,
            Description = task.Description,
            LinkUrl = task.LinkUrl,
            SubjectId = task.SubjectId,
            Type = task.Type,
            Priority = task.Priority,
            Status = task.Status,
            DueLocal = clock.ToLocal(task.DueAtUtc),
            ReminderLocal = task.ReminderAtUtc is null ? null : clock.ToLocal(task.ReminderAtUtc.Value),
            EstimatedMinutes = task.EstimatedMinutes
        };
        await LoadOptionsAsync(task.SubjectId);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        TaskItem? task = null;
        if (id is not null)
        {
            task = await FindAsync(id.Value);
            if (task is null) return NotFound();
            if (task.Origin != TaskOrigin.Personal)
            {
                TempData["toast_kind"] = "error";
                TempData["toast"] = "This task was assigned to you. You can only update your own plan for it.";
                return LocalRedirect($"/tasks/edit/{id}");
            }
            TaskId = task.Id;
            ApplyOrigin(task);
            Subtasks = task.Subtasks.OrderBy(s => s.SortOrder).ThenBy(s => s.Id).ToList();
        }
        await LoadOptionsAsync(task?.SubjectId);

        if (!string.IsNullOrWhiteSpace(Input.LinkUrl) && PageHelpers.SafeUrl(Input.LinkUrl) is null)
            ModelState.AddModelError("Input.LinkUrl", "Enter a valid web link.");
        if (Input.SubjectId is not null && SubjectOptions.All(o => o.Value != Input.SubjectId.ToString()))
            ModelState.AddModelError("Input.SubjectId", "Pick a subject from the list.");
        if (Input.ReminderLocal is not null && Input.DueLocal is not null && Input.ReminderLocal >= Input.DueLocal)
            ModelState.AddModelError("Input.ReminderLocal", "Set the reminder before the due date.");

        if (!ModelState.IsValid) return Page();

        var now = clock.NowUtc;
        if (task is null)
        {
            task = new TaskItem { OwnerId = User.Id(), CreatedAtUtc = now, Origin = TaskOrigin.Personal };
            db.Tasks.Add(task);
        }

        task.Title = Input.Title.Trim();
        task.Description = PageHelpers.Clean(Input.Description);
        task.LinkUrl = PageHelpers.SafeUrl(Input.LinkUrl);
        task.SubjectId = Input.SubjectId;
        task.Type = Input.Type;
        task.Priority = Input.Priority;
        task.DueAtUtc = clock.ToUtc(Input.DueLocal!.Value);
        task.ReminderAtUtc = Input.ReminderLocal is null ? null : clock.ToUtc(Input.ReminderLocal.Value);
        task.EstimatedMinutes = Input.EstimatedMinutes;
        tasks.Apply(task, Input.Status);
        task.UpdatedAtUtc = now;

        await db.SaveChangesAsync();
        await logger.LogAsync(User.Id(), id is null ? "Create" : "Update", "Task", task.Id, task.Title);
        TempData["toast"] = id is null ? "Task added." : "Task saved.";
        return LocalRedirect("/tasks");
    }

    public async Task<IActionResult> OnPostPlanAsync(int id)
    {
        var stale = ModelState.Keys.Where(k => k != "Plan" && !k.StartsWith("Plan.")).ToList();
        foreach (var key in stale) ModelState.Remove(key);

        var task = await FindAsync(id);
        if (task is null) return NotFound();
        if (task.Origin == TaskOrigin.Personal) return LocalRedirect($"/tasks/edit/{id}");

        TaskId = task.Id;
        ApplyOrigin(task);
        Subtasks = task.Subtasks.OrderBy(s => s.SortOrder).ThenBy(s => s.Id).ToList();

        var reminder = Plan.ReminderLocal is null ? (DateTime?)null : clock.ToUtc(Plan.ReminderLocal.Value);
        if (reminder is not null && reminder >= task.DueAtUtc)
            ModelState.AddModelError("Plan.ReminderLocal", "Set the reminder before the due date.");
        if (StatusLocked && Plan.Status != task.Status)
            ModelState.AddModelError("Plan.Status", "This task was graded, so its status is locked.");
        if (!Enum.IsDefined(Plan.Status))
            ModelState.AddModelError("Plan.Status", "Pick a status from the list.");
        if (!ModelState.IsValid) return Page();

        task.ReminderAtUtc = reminder;
        task.EstimatedMinutes = Plan.EstimatedMinutes;
        task.Notes = PageHelpers.Clean(Plan.Notes);
        tasks.Apply(task, Plan.Status);
        task.UpdatedAtUtc = clock.NowUtc;
        await db.SaveChangesAsync();
        await logger.LogAsync(User.Id(), "Update", "Task", task.Id, task.Title);
        TempData["toast"] = "Your plan was saved.";
        return LocalRedirect($"/tasks/{id}");
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var task = await FindAsync(id);
        if (task is null) return NotFound();
        if (task.Origin != TaskOrigin.Personal && task.ClassAssignmentId is not null)
        {
            TempData["toast_kind"] = "error";
            TempData["toast"] = "Assigned tasks cannot be deleted. Ask the sender to cancel the assignment.";
            return LocalRedirect($"/tasks/{id}");
        }
        db.Tasks.Remove(task);
        await db.SaveChangesAsync();
        await logger.LogAsync(User.Id(), "Delete", "Task", id, task.Title);
        TempData["toast"] = "Task deleted.";
        return LocalRedirect("/tasks");
    }

    public async Task<IActionResult> OnPostAddSubtaskAsync(int id)
    {
        var task = await FindAsync(id);
        if (task is null) return NotFound();

        var title = PageHelpers.Clean(NewSubtask);
        if (title is null || title.Length > 160)
        {
            TempData["toast_kind"] = "error";
            TempData["toast"] = "Enter a subtask of 160 characters or less.";
        }
        else if (task.Subtasks.Count >= MaxSubtasks)
        {
            TempData["toast_kind"] = "error";
            TempData["toast"] = $"A task can hold {MaxSubtasks} subtasks at most.";
        }
        else
        {
            var order = task.Subtasks.Count == 0 ? 0 : task.Subtasks.Max(s => s.SortOrder) + 1;
            task.Subtasks.Add(new SubtaskItem { Title = title, SortOrder = order });
            task.UpdatedAtUtc = clock.NowUtc;
            await db.SaveChangesAsync();
        }
        return LocalRedirect($"/tasks/edit/{id}");
    }

    public async Task<IActionResult> OnPostToggleSubtaskAsync(int id, int subtaskId)
    {
        var task = await FindAsync(id);
        var sub = task?.Subtasks.FirstOrDefault(s => s.Id == subtaskId);
        if (task is null || sub is null) return NotFound();
        sub.IsDone = !sub.IsDone;
        task.UpdatedAtUtc = clock.NowUtc;
        await db.SaveChangesAsync();
        return LocalRedirect($"/tasks/edit/{id}");
    }

    public async Task<IActionResult> OnPostRemoveSubtaskAsync(int id, int subtaskId)
    {
        var task = await FindAsync(id);
        var sub = task?.Subtasks.FirstOrDefault(s => s.Id == subtaskId);
        if (task is null || sub is null) return NotFound();
        db.Subtasks.Remove(sub);
        task.UpdatedAtUtc = clock.NowUtc;
        await db.SaveChangesAsync();
        return LocalRedirect($"/tasks/edit/{id}");
    }

    private void ApplyOrigin(TaskItem task)
    {
        if (task.Origin == TaskOrigin.Personal) return;
        Assigned = task;
        AssignedByName = task.AssignedBy?.FullName;
        CanDelete = task.ClassAssignmentId is null;
        StatusLocked = task.Score is not null;
    }

    private PlanInput PlanFor(TaskItem task) => new()
    {
        Status = task.Status,
        ReminderLocal = task.ReminderAtUtc is null ? null : clock.ToLocal(task.ReminderAtUtc.Value),
        EstimatedMinutes = task.EstimatedMinutes,
        Notes = task.Notes
    };

    private Task<TaskItem?> FindAsync(int id)
    {
        var userId = User.Id();
        return db.Tasks.Include(t => t.Subtasks).Include(t => t.AssignedBy).Include(t => t.Subject)
            .FirstOrDefaultAsync(t => t.Id == id && t.OwnerId == userId);
    }

    private async Task LoadOptionsAsync(int? includeSubjectId)
    {
        var subjects = await tasks.SubjectsForAsync(User.Id(), User.Role());
        if (includeSubjectId is not null && subjects.All(s => s.Id != includeSubjectId))
        {
            var extra = await db.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == includeSubjectId);
            if (extra is not null) subjects.Add(extra);
        }
        SubjectOptions = new() { new SelectListItem("None", "") };
        SubjectOptions.AddRange(subjects.OrderBy(s => s.Code).Select(s => new SelectListItem($"{s.Code} {s.Name}", s.Id.ToString())));
    }
}
