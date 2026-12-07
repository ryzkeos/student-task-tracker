namespace StudentTaskTracker.Domain;

public class AppUser
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string? MiddleName { get; set; }
    public string LastName { get; set; } = "";
    public UserRole Role { get; set; } = UserRole.Student;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }
    public UserProfile? Profile { get; set; }

    public string FullName => string.Join(" ", new[] { FirstName, LastName }.Where(p => !string.IsNullOrWhiteSpace(p)));
}

public class UserProfile
{
    public int UserId { get; set; }
    public AppUser? User { get; set; }
    public string SchoolNumber { get; set; } = "";
    public string? Phone { get; set; }
    public int? YearLevel { get; set; }
    public int? ProgramId { get; set; }
    public AcademicProgram? Program { get; set; }
    public int? SectionId { get; set; }
    public Section? Section { get; set; }
    public string? Department { get; set; }
    public string? AvatarFileName { get; set; }
    public string? AvatarOriginalName { get; set; }
    public long? AvatarSize { get; set; }
}

public class AcademicProgram
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
}

public class Section
{
    public int Id { get; set; }
    public int ProgramId { get; set; }
    public AcademicProgram? Program { get; set; }
    public string Name { get; set; } = "";
    public int YearLevel { get; set; }
}

public class Term
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool IsCurrent { get; set; }
}

public class Subject
{
    public int Id { get; set; }
    public int TermId { get; set; }
    public Term? Term { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public int Units { get; set; } = 3;
    public string Color { get; set; } = "#4f8cff";
    public string? Description { get; set; }
    public int? TeacherId { get; set; }
    public AppUser? Teacher { get; set; }
    public int? ProgramId { get; set; }
    public AcademicProgram? Program { get; set; }
    public int? YearLevel { get; set; }
    public List<ClassMeeting> Meetings { get; set; } = new();
    public List<Enrollment> Enrollments { get; set; } = new();
}

public class ClassMeeting
{
    public int Id { get; set; }
    public int SubjectId { get; set; }
    public Subject? Subject { get; set; }
    public DayOfWeek Day { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public string? Room { get; set; }
    public int? SectionId { get; set; }
    public Section? Section { get; set; }
}

public class Enrollment
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public AppUser? Student { get; set; }
    public int SubjectId { get; set; }
    public Subject? Subject { get; set; }
    public DateTime EnrolledAtUtc { get; set; }
}

public class TeachingLoad
{
    public int Id { get; set; }
    public int TeacherId { get; set; }
    public AppUser? Teacher { get; set; }
    public int SubjectId { get; set; }
    public Subject? Subject { get; set; }
    public int SectionId { get; set; }
    public Section? Section { get; set; }
}

public class ClassAssignment
{
    public int Id { get; set; }
    public int? SubjectId { get; set; }
    public Subject? Subject { get; set; }
    public int? SectionId { get; set; }
    public Section? Section { get; set; }
    public TaskOrigin Origin { get; set; } = TaskOrigin.Teacher;
    public AssignAudience Audience { get; set; } = AssignAudience.Students;
    public int? TargetUserId { get; set; }
    public AppUser? TargetUser { get; set; }
    public int? AssignedById { get; set; }
    public AppUser? AssignedBy { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string? LinkUrl { get; set; }
    public WorkType Type { get; set; } = WorkType.Assignment;
    public WorkPriority Priority { get; set; } = WorkPriority.Medium;
    public DateTime DueAtUtc { get; set; }
    public double? MaxScore { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public List<FileAttachment> Attachments { get; set; } = new();
}

public class FileAttachment
{
    public int Id { get; set; }
    public int? ClassAssignmentId { get; set; }
    public ClassAssignment? ClassAssignment { get; set; }
    public int? TaskId { get; set; }
    public TaskItem? Task { get; set; }
    public int? UploadedById { get; set; }
    public AppUser? UploadedBy { get; set; }
    public string StoredName { get; set; } = "";
    public string OriginalName { get; set; } = "";
    public long Size { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class TaskItem
{
    public int Id { get; set; }
    public int OwnerId { get; set; }
    public AppUser? Owner { get; set; }
    public int? SubjectId { get; set; }
    public Subject? Subject { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string? LinkUrl { get; set; }
    public string? Notes { get; set; }
    public TaskOrigin Origin { get; set; } = TaskOrigin.Personal;
    public WorkType Type { get; set; } = WorkType.Assignment;
    public WorkPriority Priority { get; set; } = WorkPriority.Medium;
    public WorkStatus Status { get; set; } = WorkStatus.Todo;
    public DateTime DueAtUtc { get; set; }
    public DateTime? ReminderAtUtc { get; set; }
    public int? EstimatedMinutes { get; set; }
    public double? Score { get; set; }
    public double? MaxScore { get; set; }
    public int? AssignedById { get; set; }
    public AppUser? AssignedBy { get; set; }
    public int? ClassAssignmentId { get; set; }
    public ClassAssignment? ClassAssignment { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public List<SubtaskItem> Subtasks { get; set; } = new();
    public List<FileAttachment> Attachments { get; set; } = new();
}

public class SubtaskItem
{
    public int Id { get; set; }
    public int TaskId { get; set; }
    public TaskItem? Task { get; set; }
    public string Title { get; set; } = "";
    public bool IsDone { get; set; }
    public int SortOrder { get; set; }
}

public class SchoolEvent
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }
    public string? Location { get; set; }
    public int? CreatedById { get; set; }
    public AppUser? CreatedBy { get; set; }
}

public class ActivityLog
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public AppUser? User { get; set; }
    public string Action { get; set; } = "";
    public string EntityType { get; set; } = "";
    public int? EntityId { get; set; }
    public string? Details { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
