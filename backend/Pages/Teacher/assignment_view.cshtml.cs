using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class AssignmentViewModel(AppDbContext db, TaskService tasks, ActivityLogger logger) : PageModel
{
    public ClassAssignment Assignment { get; private set; } = default!;
    public List<TaskItem> Rows { get; private set; } = new();
    public int Total => Rows.Count;
    public int Done => Rows.Count(t => t.Status == WorkStatus.Done);
    public int Started => Rows.Count(t => t.Status == WorkStatus.InProgress);
    public int Waiting => Rows.Count(t => t.Status == WorkStatus.Todo);
    public int Graded => Rows.Count(t => t.Score is not null);

    public async Task<IActionResult> OnGetAsync(int id)
    {
        return await LoadAsync(id) ? Page() : NotFound();
    }

    public async Task<IActionResult> OnPostGradeAsync(int id, int taskId, double? score)
    {
        var assignment = await tasks.AssignmentsFor(User.Id(), User.Role()).AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
        if (assignment is null) return NotFound();

        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == taskId && t.ClassAssignmentId == id);
        if (task is null) return NotFound();

        string? error = null;
        if (score is not null && !double.IsFinite(score.Value)) error = "Enter a valid score.";
        else if (assignment.Audience != AssignAudience.Students) error = "Only student work can be graded.";
        else if (assignment.MaxScore is null) error = "Set a top score on the assignment before grading.";
        else if (task.Status != WorkStatus.Done) error = "Only finished work can be graded.";
        else if (score is < 0) error = "Enter a score of 0 or more.";
        else if (score > assignment.MaxScore) error = "Score cannot be higher than the top score.";

        if (error is not null)
        {
            TempData["toast_kind"] = "error";
            TempData["toast"] = error;
        }
        else
        {
            task.Score = score;
            task.MaxScore = assignment.MaxScore;
            await db.SaveChangesAsync();
            await logger.LogAsync(User.Id(), "Grade", "Task", task.Id, score is null ? "Grade cleared" : $"Score {score}");
            TempData["toast"] = score is null ? "Grade cleared." : "Grade saved.";
        }
        return LocalRedirect($"/teacher/assignments/view/{id}");
    }

    private async Task<bool> LoadAsync(int id)
    {
        var assignment = await TaskService.WithTarget(tasks.AssignmentsFor(User.Id(), User.Role())).AsNoTracking()
            .Include(a => a.Attachments)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (assignment is null) return false;
        Assignment = assignment;

        Rows = await db.Tasks.AsNoTracking()
            .Include(t => t.Owner).ThenInclude(o => o!.Profile).ThenInclude(p => p!.Section).ThenInclude(s => s!.Program)
            .Include(t => t.Attachments)
            .Where(t => t.ClassAssignmentId == id)
            .OrderBy(t => t.Owner!.LastName).ThenBy(t => t.Owner!.FirstName)
            .ToListAsync();
        return true;
    }
}
