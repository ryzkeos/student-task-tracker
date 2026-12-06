using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class AssignmentEditModel(AppDbContext db, TaskService tasks, AppClock clock, ActivityLogger logger) : PageModel
{
    [BindProperty]
    public EditInput Input { get; set; } = new();

    public int AssignmentId { get; private set; }
    public string SubjectName { get; private set; } = "";
    public List<SelectListItem> TypeOptions { get; } = SelectOptions.FromEnum<WorkType>();
    public List<SelectListItem> PriorityOptions { get; } = SelectOptions.FromEnum<WorkPriority>();

    public class EditInput
    {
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

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var assignment = await tasks.AssignmentsFor(User.Id(), User.Role()).AsNoTracking()
            .Include(a => a.Subject).FirstOrDefaultAsync(a => a.Id == id);
        if (assignment is null) return NotFound();

        AssignmentId = id;
        SubjectName = $"{assignment.Subject?.Code} {assignment.Subject?.Name}".Trim();
        Input = new EditInput
        {
            Title = assignment.Title,
            Description = assignment.Description,
            LinkUrl = assignment.LinkUrl,
            Type = assignment.Type,
            Priority = assignment.Priority,
            DueLocal = clock.ToLocal(assignment.DueAtUtc),
            MaxScore = assignment.MaxScore
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var assignment = await tasks.AssignmentsFor(User.Id(), User.Role())
            .Include(a => a.Subject).FirstOrDefaultAsync(a => a.Id == id);
        if (assignment is null) return NotFound();

        AssignmentId = id;
        SubjectName = $"{assignment.Subject?.Code} {assignment.Subject?.Name}".Trim();
        if (!string.IsNullOrWhiteSpace(Input.LinkUrl) && PageHelpers.SafeUrl(Input.LinkUrl) is null)
            ModelState.AddModelError("Input.LinkUrl", "Enter a valid web link.");
        if (!ModelState.IsValid) return Page();

        var now = clock.NowUtc;
        assignment.Title = Input.Title.Trim();
        assignment.Description = PageHelpers.Clean(Input.Description);
        assignment.LinkUrl = PageHelpers.SafeUrl(Input.LinkUrl);
        assignment.Type = Input.Type;
        assignment.Priority = Input.Priority;
        assignment.DueAtUtc = clock.ToUtc(Input.DueLocal!.Value);
        assignment.MaxScore = Input.MaxScore;

        var linked = await db.Tasks.Where(t => t.ClassAssignmentId == id).ToListAsync();
        foreach (var task in linked)
        {
            task.Title = assignment.Title;
            task.Description = assignment.Description;
            task.LinkUrl = assignment.LinkUrl;
            task.Type = assignment.Type;
            task.Priority = assignment.Priority;
            task.DueAtUtc = assignment.DueAtUtc;
            task.MaxScore = assignment.MaxScore;
            task.UpdatedAtUtc = now;
        }
        await db.SaveChangesAsync();
        await logger.LogAsync(User.Id(), "Update", "Assignment", id, $"{assignment.Title}, {linked.Count} tasks updated");

        TempData["toast"] = $"Assignment saved. {linked.Count} tasks updated.";
        return LocalRedirect("/teacher/assignments");
    }
}
