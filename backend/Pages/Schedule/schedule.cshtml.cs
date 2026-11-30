using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class ScheduleModel(AppDbContext db, TaskService tasks) : PageModel
{
    private static readonly DayOfWeek[] Order =
    {
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    };

    public List<(DayOfWeek Day, List<ClassMeeting> Meetings)> Days { get; private set; } = new();
    public int Total { get; private set; }

    public async Task OnGetAsync()
    {
        var subjects = await tasks.SubjectsForAsync(User.Id(), User.Role());
        var ids = subjects.Select(s => s.Id).ToList();
        var meetings = await db.Meetings.AsNoTracking().Include(m => m.Subject).Where(m => ids.Contains(m.SubjectId)).ToListAsync();
        Total = meetings.Count;
        Days = Order.Select(d => (d, meetings.Where(m => m.Day == d).OrderBy(m => m.StartTime).ToList())).ToList();
    }
}
