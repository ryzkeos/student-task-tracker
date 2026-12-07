using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class TaskViewModel(AppDbContext db, TaskService tasks, AppClock clock) : PageModel
{
    public TaskItem Item { get; private set; } = new();
    public string? Link { get; private set; }
    public string? LinkHost { get; private set; }
    public List<SubtaskItem> Subtasks { get; private set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var userId = User.Id();
        var task = await db.Tasks.AsNoTracking()
            .Include(t => t.Subject).Include(t => t.AssignedBy).Include(t => t.Subtasks)
            .FirstOrDefaultAsync(t => t.Id == id && t.OwnerId == userId);
        if (task is null) return NotFound();

        Item = task;
        Link = PageHelpers.SafeUrl(task.LinkUrl);
        LinkHost = Link is null ? null : new Uri(Link).Host;
        Subtasks = task.Subtasks.OrderBy(s => s.SortOrder).ThenBy(s => s.Id).ToList();
        return Page();
    }

    public async Task<IActionResult> OnPostStatusAsync(int id, WorkStatus status)
    {
        var result = await tasks.SetStatusAsync(User.Id(), id, status);
        if (result == StatusResult.NotFound) return NotFound();
        if (result == StatusResult.Locked)
        {
            TempData["toast_kind"] = "error";
            TempData["toast"] = "This task was graded, so its status is locked.";
            return LocalRedirect($"/tasks/{id}");
        }
        TempData["toast"] = status == WorkStatus.Done ? "Task marked as done." : "Task updated.";
        return LocalRedirect($"/tasks/{id}");
    }

    public async Task<IActionResult> OnPostToggleSubtaskAsync(int id, int subtaskId)
    {
        var userId = User.Id();
        var task = await db.Tasks.Include(t => t.Subtasks).FirstOrDefaultAsync(t => t.Id == id && t.OwnerId == userId);
        var sub = task?.Subtasks.FirstOrDefault(s => s.Id == subtaskId);
        if (task is null || sub is null) return NotFound();
        sub.IsDone = !sub.IsDone;
        task.UpdatedAtUtc = clock.NowUtc;
        await db.SaveChangesAsync();
        return LocalRedirect($"/tasks/{id}");
    }
}
