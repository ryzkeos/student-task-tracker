using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class AssignModel(AppDbContext db, TaskService tasks, AppClock clock, ActivityLogger logger) : PageModel
{
    [BindProperty]
    public AssignInput Input { get; set; } = new();

    public List<SelectListItem> SubjectOptions { get; private set; } = new();
    public List<SelectListItem> TypeOptions { get; } = SelectOptions.FromEnum<WorkType>();
    public List<SelectListItem> PriorityOptions { get; } = SelectOptions.FromEnum<WorkPriority>();
    public int StudentCount { get; private set; }

    public class AssignInput
    {
        [Required(ErrorMessage = "Pick a subject.")]
        public int? SubjectId { get; set; }

        [Required(ErrorMessage = "Enter a title.")]
        [StringLength(160, ErrorMessage = "Use 160 characters or less.")]
        public string Title { get; set; } = "";

        [StringLength(2000, ErrorMessage = "Use 2000 characters or less.")]
        public string? Description { get; set; }

        public WorkType Type { get; set; } = WorkType.Assignment;
        public WorkPriority Priority { get; set; } = WorkPriority.Medium;

        [Required(ErrorMessage = "Pick a due date and time.")]
        public DateTime? DueLocal { get; set; }

        [Range(0, 100000, ErrorMessage = "Enter a score of 0 or more.")]
        public double? MaxScore { get; set; }
    }

    public async Task OnGetAsync()
    {
        await LoadOptionsAsync();
        Input.DueLocal = clock.TodayLocal.AddDays(7).AddHours(23).AddMinutes(59);
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadOptionsAsync();
        if (Input.SubjectId is not null && SubjectOptions.All(o => o.Value != Input.SubjectId.ToString()))
            ModelState.AddModelError("Input.SubjectId", "Pick one of your subjects.");
        if (!ModelState.IsValid) return Page();

        var studentIds = await db.Enrollments.AsNoTracking()
            .Where(e => e.SubjectId == Input.SubjectId && e.Student!.IsActive)
            .Select(e => e.StudentId).ToListAsync();
        if (studentIds.Count == 0)
        {
            ModelState.AddModelError("Input.SubjectId", "No students are enrolled in this subject yet.");
            return Page();
        }

        var now = clock.NowUtc;
        var due = clock.ToUtc(Input.DueLocal!.Value);
        var teacherId = User.Id();
        foreach (var studentId in studentIds)
        {
            db.Tasks.Add(new TaskItem
            {
                OwnerId = studentId,
                SubjectId = Input.SubjectId,
                AssignedById = teacherId,
                Title = Input.Title.Trim(),
                Description = PageHelpers.Clean(Input.Description),
                Type = Input.Type,
                Priority = Input.Priority,
                Status = WorkStatus.Todo,
                DueAtUtc = due,
                MaxScore = Input.MaxScore,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            });
        }
        await db.SaveChangesAsync();
        await logger.LogAsync(teacherId, "Assign", "Task", null, $"{Input.Title.Trim()} to {studentIds.Count} students");

        TempData["toast"] = $"Task sent to {studentIds.Count} {(studentIds.Count == 1 ? "student" : "students")}.";
        return LocalRedirect("/teacher/assign");
    }

    private async Task LoadOptionsAsync()
    {
        var subjects = await tasks.SubjectsForAsync(User.Id(), User.Role());
        SubjectOptions = new() { new SelectListItem("Select Subject", "") };
        SubjectOptions.AddRange(subjects.Select(s => new SelectListItem($"{s.Code} {s.Name}", s.Id.ToString())));
        var ids = subjects.Select(s => s.Id).ToList();
        StudentCount = await db.Enrollments.AsNoTracking().Where(e => ids.Contains(e.SubjectId)).Select(e => e.StudentId).Distinct().CountAsync();
    }
}
