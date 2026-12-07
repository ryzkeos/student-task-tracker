using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class ScheduleModel(TaskService tasks) : PageModel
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
        var meetings = await tasks.MeetingsForAsync(User.Id(), User.Role());
        Total = meetings.Count;
        Days = Order.Select(d => (d, meetings.Where(m => m.Day == d).OrderBy(m => m.StartTime).ToList())).ToList();
    }
}
