using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class DashboardModel(AppDbContext db, TaskService tasks, AppClock clock) : PageModel
{
    public TaskSummary Summary { get; private set; } = new(0, 0, 0, 0, 0, 0, 0, 0);
    public List<TaskItem> DueSoon { get; private set; } = new();
    public List<TaskItem> Overdue { get; private set; } = new();
    public List<SchoolEvent> Events { get; private set; } = new();
    public List<ClassMeeting> TodayClasses { get; private set; } = new();
    public List<(string Label, string Value)> StaffStats { get; private set; } = new();
    public string Greeting { get; private set; } = "";

    public async Task OnGetAsync()
    {
        var userId = User.Id();
        var role = User.Role();
        var now = clock.NowUtc;
        var today = clock.ToLocal(now);

        Greeting = $"{(today.Hour < 12 ? "Good morning" : today.Hour < 18 ? "Good afternoon" : "Good evening")}, {User.DisplayName().Split(' ')[0]}.";
        Summary = await tasks.GetSummaryAsync(userId);

        var mine = db.Tasks.AsNoTracking().Include(t => t.Subject).Where(t => t.OwnerId == userId && t.Status != WorkStatus.Done);
        DueSoon = await mine.Where(t => t.DueAtUtc >= now).OrderBy(t => t.DueAtUtc).Take(6).ToListAsync();
        Overdue = await mine.Where(t => t.DueAtUtc < now).OrderBy(t => t.DueAtUtc).Take(6).ToListAsync();
        Events = await db.Events.AsNoTracking().Where(e => (e.EndsAtUtc ?? e.StartsAtUtc) >= now).OrderBy(e => e.StartsAtUtc).Take(5).ToListAsync();

        var subjects = await tasks.SubjectsForAsync(userId, role);
        var subjectIds = subjects.Select(s => s.Id).ToList();
        var day = today.DayOfWeek;
        var meetings = await db.Meetings.AsNoTracking().Include(m => m.Subject)
            .Where(m => m.Day == day && subjectIds.Contains(m.SubjectId)).ToListAsync();
        TodayClasses = meetings.OrderBy(m => m.StartTime).ToList();

        if (role == UserRole.Teacher)
        {
            var enrolled = await db.Enrollments.AsNoTracking().Where(e => e.Subject!.TeacherId == userId).Select(e => e.StudentId).Distinct().CountAsync();
            var assigned = await db.Tasks.AsNoTracking().CountAsync(t => t.AssignedById == userId);
            StaffStats = new() { ("My Subjects", subjects.Count.ToString()), ("My Students", enrolled.ToString()), ("Tasks Assigned", assigned.ToString()) };
        }
        else if (role == UserRole.Admin)
        {
            var users = await db.Users.AsNoTracking().CountAsync();
            var active = await db.Users.AsNoTracking().CountAsync(u => u.IsActive);
            var students = await db.Users.AsNoTracking().CountAsync(u => u.Role == UserRole.Student);
            var allTasks = await db.Tasks.AsNoTracking().CountAsync();
            StaffStats = new() { ("Users", users.ToString()), ("Active Users", active.ToString()), ("Students", students.ToString()), ("All Tasks", allTasks.ToString()) };
        }
    }
}
