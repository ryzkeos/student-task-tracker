namespace StudentTaskTracker.Domain;

public enum UserRole
{
    Student = 0,
    Teacher = 1,
    Admin = 2
}

public enum TaskOrigin
{
    Personal,
    Teacher,
    Admin
}

public enum AssignAudience
{
    Students,
    Teachers
}

public enum WorkType
{
    Assignment,
    Quiz,
    Exam,
    Project,
    Activity,
    Reading,
    Other
}

public enum WorkPriority
{
    Low,
    Medium,
    High
}

public enum WorkStatus
{
    Todo,
    InProgress,
    Done
}
