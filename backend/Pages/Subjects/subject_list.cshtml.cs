using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class SubjectListModel(AppDbContext db, ActivityLogger logger) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public SubjectFilter Filter { get; set; } = new();

    public class SubjectFilter
    {
        public string? Q { get; set; }
        public int? TermId { get; set; }
    }

    public bool HasFilters { get; private set; }

    public record SubjectRow(Subject Subject, int StudentCount, bool IsEnrolled);

    public List<SubjectRow> Rows { get; private set; } = new();
    public List<SelectListItem> TermOptions { get; private set; } = new();
    public bool CanEnroll => User.Role() == UserRole.Student;

    public async Task OnGetAsync()
    {
        TermOptions = await SelectOptions.TermsAsync(db);
        HasFilters = !string.IsNullOrWhiteSpace(Filter.Q) || Filter.TermId is not null;
        if (Filter.TermId is null)
        {
            var current = await db.Terms.AsNoTracking().Where(t => t.IsCurrent).Select(t => (int?)t.Id).FirstOrDefaultAsync();
            Filter.TermId = current ?? await db.Terms.AsNoTracking().OrderByDescending(t => t.StartDate).Select(t => (int?)t.Id).FirstOrDefaultAsync();
        }

        var userId = User.Id();
        var query = db.Subjects.AsNoTracking()
            .Include(s => s.Teacher).Include(s => s.Meetings)
            .Where(s => s.TermId == Filter.TermId);
        var q = Filter.Q?.Trim();
        if (!string.IsNullOrEmpty(q))
            query = query.Where(s => EF.Functions.Like(s.Code, $"%{q}%") || EF.Functions.Like(s.Name, $"%{q}%"));
        var subjects = await query.OrderBy(s => s.Code).ToListAsync();

        var ids = subjects.Select(s => s.Id).ToList();
        var counts = await db.Enrollments.AsNoTracking().Where(e => ids.Contains(e.SubjectId))
            .GroupBy(e => e.SubjectId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
        var mine = (await db.Enrollments.AsNoTracking().Where(e => e.StudentId == userId && ids.Contains(e.SubjectId))
            .Select(e => e.SubjectId).ToListAsync()).ToHashSet();

        Rows = subjects.Select(s => new SubjectRow(s, counts.GetValueOrDefault(s.Id), mine.Contains(s.Id))).ToList();
    }

    public async Task<IActionResult> OnPostEnrollAsync(int id)
    {
        if (!CanEnroll) return Forbid();
        var userId = User.Id();
        if (!await db.Subjects.AnyAsync(s => s.Id == id))
        {
            TempData["toast_kind"] = "error";
            TempData["toast"] = "That subject was not found.";
        }
        else if (!await db.Enrollments.AnyAsync(e => e.StudentId == userId && e.SubjectId == id))
        {
            db.Enrollments.Add(new Enrollment { StudentId = userId, SubjectId = id, EnrolledAtUtc = DateTime.UtcNow });
            await db.SaveChangesAsync();
            await logger.LogAsync(userId, "Enroll", "Subject", id);
            TempData["toast"] = "You are enrolled.";
        }
        return LocalRedirect(PageHelpers.BackTo(Request, "/subjects"));
    }

    public async Task<IActionResult> OnPostDropAsync(int id)
    {
        if (!CanEnroll) return Forbid();
        var userId = User.Id();
        var enrollment = await db.Enrollments.FirstOrDefaultAsync(e => e.StudentId == userId && e.SubjectId == id);
        if (enrollment is not null)
        {
            db.Enrollments.Remove(enrollment);
            await db.SaveChangesAsync();
            await logger.LogAsync(userId, "Drop", "Subject", id);
            TempData["toast"] = "Subject dropped.";
        }
        return LocalRedirect(PageHelpers.BackTo(Request, "/subjects"));
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        if (!User.IsAdmin()) return Forbid();
        var subject = await db.Subjects.FirstOrDefaultAsync(s => s.Id == id);
        if (subject is not null)
        {
            db.Subjects.Remove(subject);
            await db.SaveChangesAsync();
            await logger.LogAsync(User.Id(), "Delete", "Subject", id, subject.Code);
            TempData["toast"] = "Subject deleted.";
        }
        return LocalRedirect(PageHelpers.BackTo(Request, "/subjects"));
    }

    public string MeetingSummary(Subject subject)
    {
        if (subject.Meetings.Count == 0) return "Not Set";
        return string.Join(", ", subject.Meetings.OrderBy(m => m.Day).ThenBy(m => m.StartTime)
            .Select(m => $"{m.Day.ToString()[..3]} {m.StartTime:HH\\:mm}"));
    }
}
