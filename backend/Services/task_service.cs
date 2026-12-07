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

public enum StatusResult
{
    Ok,
    NotFound,
    Locked
}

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

    public async Task<StatusResult> SetStatusAsync(int userId, int taskId, WorkStatus status)
    {
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == taskId && t.OwnerId == userId);
        if (task is null) return StatusResult.NotFound;
        if (task.Score is not null && task.Origin != TaskOrigin.Personal && task.Status != status) return StatusResult.Locked;
        Apply(task, status);
        task.UpdatedAtUtc = clock.NowUtc;
        await db.SaveChangesAsync();
        return StatusResult.Ok;
    }

    public void Apply(TaskItem task, WorkStatus status)
    {
        task.Status = status;
        task.CompletedAtUtc = status == WorkStatus.Done ? (task.CompletedAtUtc ?? clock.NowUtc) : null;
    }

    public static TaskItem ForStudent(ClassAssignment assignment, int studentId, DateTime nowUtc) =>
        ForRecipient(assignment, studentId, nowUtc);

    public static TaskItem ForRecipient(ClassAssignment assignment, int ownerId, DateTime nowUtc)
    {
        var task = new TaskItem
        {
            OwnerId = ownerId,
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

    public IQueryable<ClassAssignment> AssignmentsFor(int userId, UserRole role)
    {
        if (role == UserRole.Admin) return db.ClassAssignments.AsQueryable();
        if (role != UserRole.Teacher) return db.ClassAssignments.Where(a => false);
        return db.ClassAssignments.Where(a => a.Origin == TaskOrigin.Teacher && a.AssignedById == userId && a.SubjectId != null
            && db.TeachingLoads.Any(l => l.TeacherId == userId && l.SubjectId == a.SubjectId
                && (a.SectionId == null || l.SectionId == a.SectionId)));
    }

    public const int MaxMaterials = 5;
    public const int MaxSubmissions = 3;

    public async Task<bool> CanOpenFileAsync(FileAttachment file, int userId, UserRole role)
    {
        if (role == UserRole.Admin) return true;
        if (file.ClassAssignmentId is int assignmentId)
        {
            if (await db.ClassAssignments.AnyAsync(a => a.Id == assignmentId && a.AssignedById == userId)) return true;
            return await db.Tasks.AnyAsync(t => t.ClassAssignmentId == assignmentId && t.OwnerId == userId);
        }
        if (file.TaskId is int taskId)
        {
            if (await db.Tasks.AnyAsync(t => t.Id == taskId && t.OwnerId == userId)) return true;
            if (role != UserRole.Teacher) return false;
            var parent = await db.Tasks.Where(t => t.Id == taskId).Select(t => t.ClassAssignmentId).FirstOrDefaultAsync();
            return parent is int parentId && await AssignmentsFor(userId, role).AnyAsync(a => a.Id == parentId);
        }
        return false;
    }

    public static IQueryable<ClassAssignment> WithTarget(IQueryable<ClassAssignment> query) =>
        query.Include(a => a.Subject).Include(a => a.Section).ThenInclude(s => s!.Program).Include(a => a.TargetUser);

    public static string TargetLabel(ClassAssignment a)
    {
        if (a.Audience == AssignAudience.Teachers)
            return a.TargetUser is null ? "All Teachers" : $"Teacher {a.TargetUser.FullName}";
        var subject = a.Subject is null ? "" : $"{a.Subject.Code} {a.Subject.Name}".Trim();
        var section = a.SectionId is null ? "" : PageHelpers.SectionLabel(a.Section);
        if (subject.Length > 0 && section.Length > 0) return $"{subject} ({section})";
        if (subject.Length > 0) return $"{subject} (All Sections)";
        return section.Length > 0 ? $"All Students, {section}" : "All Students";
    }

    public static string LoadLabel(TeachingLoad load) =>
        $"{load.Subject?.Code} {load.Subject?.Name} ({PageHelpers.SectionLabel(load.Section)})".Trim();

    public Task<List<TeachingLoad>> LoadsForAsync(int teacherId) =>
        db.TeachingLoads.AsNoTracking()
            .Include(l => l.Subject).Include(l => l.Section).ThenInclude(s => s!.Program)
            .Where(l => l.TeacherId == teacherId)
            .OrderBy(l => l.Subject!.Code).ThenBy(l => l.Section!.YearLevel).ThenBy(l => l.Section!.Name)
            .ToListAsync();

    public Task<List<int>> StudentIdsAsync(int? subjectId, int? sectionId)
    {
        var query = db.Users.AsNoTracking().Where(u => u.Role == UserRole.Student && u.IsActive);
        if (subjectId is not null)
            query = query.Where(u => db.Enrollments.Any(e => e.StudentId == u.Id && e.SubjectId == subjectId));
        if (sectionId is not null)
            query = query.Where(u => u.Profile != null && u.Profile.SectionId == sectionId);
        return query.Select(u => u.Id).ToListAsync();
    }

    public async Task<(int Added, int Removed)> SyncStudentAsync(int studentId)
    {
        var now = clock.NowUtc;
        var profile = await db.Profiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == studentId);
        var sectionId = profile?.SectionId;

        var enrollments = await db.Enrollments.Include(e => e.Subject).ThenInclude(s => s!.Term)
            .Where(e => e.StudentId == studentId).ToListAsync();
        var closed = enrollments.Where(e => IsClosed(e.Subject, profile)).ToList();
        db.Enrollments.RemoveRange(closed);
        var open = enrollments.Except(closed).Select(e => e.SubjectId).ToHashSet();

        var mine = await db.Tasks.Include(t => t.ClassAssignment)
            .Where(t => t.OwnerId == studentId && t.ClassAssignmentId != null).ToListAsync();
        var stale = mine.Where(t => t.Status == WorkStatus.Todo && t.ClassAssignment is not null
            && ((t.ClassAssignment.SectionId != null && t.ClassAssignment.SectionId != sectionId)
                || (t.ClassAssignment.SubjectId != null && !open.Contains(t.ClassAssignment.SubjectId.Value)))).ToList();
        db.Tasks.RemoveRange(stale);

        var have = mine.Select(t => t.ClassAssignmentId!.Value).ToHashSet();
        var candidates = await db.ClassAssignments.AsNoTracking()
            .Where(a => a.Audience == AssignAudience.Students && a.DueAtUtc >= now).ToListAsync();
        var added = candidates.Where(a => !have.Contains(a.Id) && Qualifies(a, open, sectionId)).ToList();
        foreach (var assignment in added) db.Tasks.Add(ForRecipient(assignment, studentId, now));

        await db.SaveChangesAsync();
        return (added.Count, stale.Count);
    }

    private static bool IsClosed(Subject? subject, UserProfile? profile) =>
        subject?.Term is { IsCurrent: true }
        && ((subject.ProgramId is not null && subject.ProgramId != profile?.ProgramId)
            || (subject.YearLevel is not null && subject.YearLevel != profile?.YearLevel));

    private static bool Qualifies(ClassAssignment a, HashSet<int> subjects, int? sectionId)
    {
        if (a.SubjectId is int subjectId)
            return subjects.Contains(subjectId) && (a.SectionId is null || a.SectionId == sectionId);
        return a.SectionId is not null && a.SectionId == sectionId;
    }

    public async Task<List<ClassMeeting>> MeetingsForAsync(int userId, UserRole role, DayOfWeek? day = null)
    {
        var subjects = await SubjectsForAsync(userId, role);
        var ids = subjects.Select(s => s.Id).ToList();
        var query = db.Meetings.AsNoTracking()
            .Include(m => m.Subject)
            .Include(m => m.Section).ThenInclude(s => s!.Program)
            .Where(m => ids.Contains(m.SubjectId));
        if (day is not null) query = query.Where(m => m.Day == day);
        if (role == UserRole.Teacher)
        {
            query = query.Where(m => m.SectionId == null
                || db.TeachingLoads.Any(l => l.TeacherId == userId && l.SubjectId == m.SubjectId && l.SectionId == m.SectionId));
        }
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
            UserRole.Teacher => db.Subjects.AsNoTracking()
                .Where(s => s.TeacherId == userId || db.TeachingLoads.Any(l => l.TeacherId == userId && l.SubjectId == s.Id))
                .OrderBy(s => s.Code).ToListAsync(),
            _ => db.Subjects.AsNoTracking()
                .Where(s => s.Enrollments.Any(e => e.StudentId == userId))
                .OrderBy(s => s.Code).ToListAsync()
        };
}
