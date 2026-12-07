using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class TaskViewModel(AppDbContext db, TaskService tasks, AppClock clock, FileService files) : PageModel
{
    public TaskItem Item { get; private set; } = new();
    public string? Link { get; private set; }
    public string? LinkHost { get; private set; }
    public List<SubtaskItem> Subtasks { get; private set; } = new();
    public List<FileAttachment> Materials { get; private set; } = new();
    public List<FileAttachment> Submissions { get; private set; } = new();
    public bool CanSubmit { get; private set; }
    public bool CanAddSubmission => CanSubmit && Submissions.Count < TaskService.MaxSubmissions;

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
        if (task.ClassAssignmentId is int assignmentId)
            Materials = await db.FileAttachments.AsNoTracking().Where(f => f.ClassAssignmentId == assignmentId).OrderBy(f => f.Id).ToListAsync();
        Submissions = await db.FileAttachments.AsNoTracking().Where(f => f.TaskId == task.Id).OrderBy(f => f.Id).ToListAsync();
        CanSubmit = CanSubmitTo(task);
        return Page();
    }

    private bool CanSubmitTo(TaskItem task) =>
        User.Role() == UserRole.Student && task.Origin != TaskOrigin.Personal && task.ClassAssignmentId is not null && task.Score is null;

    private IActionResult Fail(int id, string message)
    {
        TempData["toast_kind"] = "error";
        TempData["toast"] = message;
        return LocalRedirect($"/tasks/{id}");
    }

    [RequestSizeLimit(12 * 1024 * 1024)]
    public async Task<IActionResult> OnPostUploadAsync(int id, IFormFile? file)
    {
        var userId = User.Id();
        var task = await db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id && t.OwnerId == userId);
        if (task is null) return NotFound();
        if (!CanSubmitTo(task)) return Fail(id, "You cannot upload files to this task.");
        if (await db.FileAttachments.CountAsync(f => f.TaskId == id) >= TaskService.MaxSubmissions)
            return Fail(id, $"You can upload {TaskService.MaxSubmissions} files at most. Remove one first.");

        var saved = await files.SaveAsync(file);
        if (saved.Error is not null) return Fail(id, saved.Error);

        db.FileAttachments.Add(new FileAttachment
        {
            TaskId = id,
            UploadedById = userId,
            StoredName = saved.StoredName!,
            OriginalName = saved.OriginalName!,
            Size = saved.Size,
            CreatedAtUtc = clock.NowUtc
        });
        try
        {
            await db.SaveChangesAsync();
        }
        catch
        {
            files.Delete(saved.StoredName);
            throw;
        }
        TempData["toast"] = "File uploaded.";
        return LocalRedirect($"/tasks/{id}");
    }

    public async Task<IActionResult> OnPostRemoveFileAsync(int id, int fileId)
    {
        var userId = User.Id();
        var task = await db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id && t.OwnerId == userId);
        if (task is null) return NotFound();
        if (!CanSubmitTo(task)) return Fail(id, "This task was graded, so its files are locked.");

        var file = await db.FileAttachments.FirstOrDefaultAsync(f => f.Id == fileId && f.TaskId == id);
        if (file is null) return NotFound();

        db.FileAttachments.Remove(file);
        await db.SaveChangesAsync();
        files.Delete(file.StoredName);
        TempData["toast"] = "File removed.";
        return LocalRedirect($"/tasks/{id}");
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
