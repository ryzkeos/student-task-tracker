using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;

namespace StudentTaskTracker.Services;

public record TaskSummary(
    int Total,
    int Todo,
    int InProgress,
    int Done,
    int Overdue,
    int DueToday,
    int DueThisWeek,
    int CompletionPercent);

public class TaskService(AppDbContext db, AppClock clock)
{
    public async Task<TaskSummary> GetSummaryAsync(int userId)
    {
        var nowUtc = clock.NowUtc;
        var dayStartUtc = clock.ToUtc(clock.TodayLocal);
        var dayEndUtc = dayStartUtc.AddDays(1);
        var weekEndUtc = dayStartUtc.AddDays(7);

        var mine = db.Tasks.AsNoTracking().Where(t => t.OwnerId == userId);
        var total = await mine.CountAsync();
        var todo = await mine.CountAsync(t => t.Status == WorkStatus.Todo);
        var progress = await mine.CountAsync(t => t.Status == WorkStatus.InProgress);
        var done = await mine.CountAsync(t => t.Status == WorkStatus.Done);
        var overdue = await mine.CountAsync(t => t.Status != WorkStatus.Done && t.DueAtUtc < nowUtc);
        var today = await mine.CountAsync(t => t.Status != WorkStatus.Done && t.DueAtUtc >= dayStartUtc && t.DueAtUtc < dayEndUtc);
        var week = await mine.CountAsync(t => t.Status != WorkStatus.Done && t.DueAtUtc >= dayStartUtc && t.DueAtUtc < weekEndUtc);
        var percent = total == 0 ? 0 : (int)Math.Round(done * 100.0 / total);
        return new TaskSummary(total, todo, progress, done, overdue, today, week, percent);
    }

    public async Task<bool> SetStatusAsync(int userId, int taskId, WorkStatus status)
    {
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == taskId && t.OwnerId == userId);
        if (task is null) return false;
        Apply(task, status);
        task.UpdatedAtUtc = clock.NowUtc;
        await db.SaveChangesAsync();
        return true;
    }

    public void Apply(TaskItem task, WorkStatus status)
    {
        task.Status = status;
        task.CompletedAtUtc = status == WorkStatus.Done ? (task.CompletedAtUtc ?? clock.NowUtc) : null;
    }

    public static TaskItem ForStudent(ClassAssignment assignment, int studentId, DateTime nowUtc)
    {
        var task = new TaskItem
        {
            OwnerId = studentId,
            SubjectId = assignment.SubjectId,
            AssignedById = assignment.AssignedById,
            Origin = assignment.Origin,
            Title = assignment.Title,
            Description = assignment.Description,
            LinkUrl = assignment.LinkUrl,
            Type = assignment.Type,
            Priority = assignment.Priority,
            Status = WorkStatus.Todo,
            DueAtUtc = assignment.DueAtUtc,
            MaxScore = assignment.MaxScore,
            CreatedAtUtc = nowUtc,
            UpdatedAtUtc = nowUtc
        };
        if (assignment.Id == 0) task.ClassAssignment = assignment;
        else task.ClassAssignmentId = assignment.Id;
        return task;
    }

    public IQueryable<ClassAssignment> AssignmentsFor(int userId, UserRole role) =>
        role == UserRole.Admin
            ? db.ClassAssignments.AsQueryable()
            : db.ClassAssignments.Where(a => a.Subject!.TeacherId == userId);

    public async Task<List<ClassMeeting>> MeetingsForAsync(int userId, UserRole role, DayOfWeek? day = null)
    {
        var subjects = await SubjectsForAsync(userId, role);
        var ids = subjects.Select(s => s.Id).ToList();
        var query = db.Meetings.AsNoTracking()
            .Include(m => m.Subject)
            .Include(m => m.Section).ThenInclude(s => s!.Program)
            .Where(m => ids.Contains(m.SubjectId));
        if (day is not null) query = query.Where(m => m.Day == day);
        if (role == UserRole.Student)
        {
            var sectionId = await db.Profiles.AsNoTracking().Where(p => p.UserId == userId).Select(p => p.SectionId).FirstOrDefaultAsync();
            query = query.Where(m => m.SectionId == null || m.SectionId == sectionId);
        }
        return await query.ToListAsync();
    }

    public Task<List<Subject>> SubjectsForAsync(int userId, UserRole role) =>
        role switch
        {
            UserRole.Admin => db.Subjects.AsNoTracking().OrderBy(s => s.Code).ToListAsync(),
            UserRole.Teacher => db.Subjects.AsNoTracking().Where(s => s.TeacherId == userId).OrderBy(s => s.Code).ToListAsync(),
            _ => db.Subjects.AsNoTracking()
                .Where(s => s.Enrollments.Any(e => e.StudentId == userId))
                .OrderBy(s => s.Code).ToListAsync()
        };
}
