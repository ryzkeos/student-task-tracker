using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class AssignmentsModel(AppDbContext db, TaskService tasks, ActivityLogger logger, FileService files) : PageModel
{
    public record AssignmentRow(ClassAssignment Assignment, int Total, int Done, int InProgress);

    public List<AssignmentRow> Rows { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var items = await TaskService.WithTarget(tasks.AssignmentsFor(User.Id(), User.Role()))
            .OrderByDescending(a => a.CreatedAtUtc).Take(100).ToListAsync();
        var ids = items.Select(a => a.Id).ToList();
        var states = await db.Tasks.AsNoTracking()
            .Where(t => t.ClassAssignmentId != null && ids.Contains(t.ClassAssignmentId.Value))
            .Select(t => new { Id = t.ClassAssignmentId!.Value, t.Status }).ToListAsync();

        Rows = items.Select(a =>
        {
            var mine = states.Where(x => x.Id == a.Id).ToList();
            return new AssignmentRow(a, mine.Count, mine.Count(x => x.Status == WorkStatus.Done), mine.Count(x => x.Status == WorkStatus.InProgress));
        }).ToList();
    }

    public async Task<IActionResult> OnPostCancelAsync(int id)
    {
        var assignment = await tasks.AssignmentsFor(User.Id(), User.Role()).FirstOrDefaultAsync(a => a.Id == id);
        if (assignment is null) return NotFound();

        var stored = await db.FileAttachments.AsNoTracking()
            .Where(f => f.ClassAssignmentId == id
                || (f.TaskId != null && db.Tasks.Any(t => t.Id == f.TaskId && t.ClassAssignmentId == id && t.Status == WorkStatus.Todo)))
            .Select(f => f.StoredName).ToListAsync();
        var removed = await db.Tasks.Where(t => t.ClassAssignmentId == id && t.Status == WorkStatus.Todo).ExecuteDeleteAsync();
        db.ClassAssignments.Remove(assignment);
        await db.SaveChangesAsync();
        foreach (var name in stored) files.Delete(name);
        await logger.LogAsync(User.Id(), "Cancel", "Assignment", id, $"{assignment.Title}, {removed} unstarted tasks removed");

        TempData["toast"] = $"Assignment cancelled. {removed} unstarted tasks removed.";
        return LocalRedirect("/teacher/assignments");
    }
}
