using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Data;

public static class MockData
{
    public const string TeacherPassword = "Teacher123";
    public const string StudentPassword = "Student123";

    private static readonly string[] StudentNames =
    {
        "Maria Santos", "Jose Reyes", "Ana Cruz", "Miguel Garcia", "Sofia Mendoza", "Carlo Bautista", "Bea Villanueva", "Luis Ramos"
    };

    private static readonly string[] TeacherNames = { "Elena Navarro", "Ramon Dizon", "Liza Aquino" };

    private record SubjectSeed(string Code, string Name, int Units, string Color, int Teacher, DayOfWeek Day, int Hour, string Room);

    private static readonly SubjectSeed[] Subjects =
    {
        new("DSA101", "Data Structures and Algorithms", 3, "#4f8cff", 0, DayOfWeek.Monday, 8, "Lab 1"),
        new("DBS101", "Database Systems", 3, "#1fb5a3", 1, DayOfWeek.Tuesday, 10, "Room 204"),
        new("WEB101", "Web Development", 3, "#e0a43a", 2, DayOfWeek.Wednesday, 13, "Lab 2"),
        new("NET101", "Computer Networks", 3, "#c75bd6", 0, DayOfWeek.Thursday, 9, "Room 310"),
        new("MTH201", "Discrete Mathematics", 3, "#e5604d", 1, DayOfWeek.Friday, 8, "Room 105"),
        new("PE101", "Physical Education", 2, "#6aa84f", 2, DayOfWeek.Saturday, 9, "Gym")
    };

    private record TaskSeed(string Title, WorkType Type, WorkPriority Priority, WorkStatus Status, int DueInDays, int Hour, string[] Steps, bool FromTeacher = false);

    private static readonly TaskSeed[] Tasks =
    {
        new("Linked list implementation", WorkType.Project, WorkPriority.High, WorkStatus.InProgress, 5, 17, new[] { "Define the node class", "Write append and remove", "Test with sample input" }),
        new("Quiz 3: Normalization", WorkType.Quiz, WorkPriority.Medium, WorkStatus.Todo, 2, 9, new[] { "Review 1NF to 3NF", "Solve the practice set" }, true),
        new("Portfolio landing page", WorkType.Project, WorkPriority.High, WorkStatus.Todo, 9, 23, new[] { "Sketch the layout", "Build the HTML", "Add responsive styles" }),
        new("Read chapter 5: Routing", WorkType.Reading, WorkPriority.Low, WorkStatus.Done, -3, 18, Array.Empty<string>()),
        new("Problem set 4", WorkType.Assignment, WorkPriority.Medium, WorkStatus.Todo, -1, 12, new[] { "Do items 1 to 5", "Do items 6 to 10" }),
        new("Midterm exam review", WorkType.Exam, WorkPriority.High, WorkStatus.InProgress, 7, 8, new[] { "Collect past quizzes", "Make a reviewer", "Group study" }, true),
        new("Lab activity: Subnetting", WorkType.Activity, WorkPriority.Medium, WorkStatus.Done, -6, 15, Array.Empty<string>()),
        new("Fitness log week 12", WorkType.Other, WorkPriority.Low, WorkStatus.Todo, 3, 20, Array.Empty<string>())
    };

    public static string Load(AppDbContext db, PasswordService passwords)
    {
        if (db.Users.Any(u => u.Email == "teacher1@local.com"))
            return "Mock data is already loaded. Run npm run seed:reset first to load it again.";

        var admin = db.Users.First(u => u.Role == UserRole.Admin);
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);

        var programs = new[]
        {
            ProgramFor(db, "BSIT", "Bachelor of Science in Information Technology"),
            ProgramFor(db, "BSCS", "Bachelor of Science in Computer Science"),
            ProgramFor(db, "BSIS", "Bachelor of Science in Information Systems")
        };
        db.SaveChanges();
        var sections = new List<Section>();
        foreach (var program in programs)
        {
            foreach (var year in new[] { 1, 2 })
            {
                foreach (var name in new[] { "A", "B" })
                {
                    var section = db.Sections.FirstOrDefault(s => s.ProgramId == program.Id && s.YearLevel == year && s.Name == name)
                        ?? db.Sections.Add(new Section { ProgramId = program.Id, YearLevel = year, Name = name }).Entity;
                    sections.Add(section);
                }
            }
        }
        db.SaveChanges();

        var term = db.Terms.FirstOrDefault(t => t.IsCurrent);
        if (term is null)
        {
            db.Terms.Add(new Term { Name = "Previous Semester", StartDate = today.AddDays(-250), EndDate = today.AddDays(-120) });
            term = db.Terms.Add(new Term { Name = $"First Semester {today.Year}-{today.Year + 1}", StartDate = today.AddDays(-80), EndDate = today.AddDays(60), IsCurrent = true }).Entity;
            db.SaveChanges();
        }

        var teachers = new List<AppUser>();
        for (var i = 0; i < TeacherNames.Length; i++)
        {
            var parts = TeacherNames[i].Split(' ');
            teachers.Add(db.Users.Add(new AppUser
            {
                Email = $"teacher{i + 1}@local.com",
                PasswordHash = passwords.Hash(TeacherPassword),
                FirstName = parts[0],
                LastName = parts[1],
                Role = UserRole.Teacher,
                IsActive = true,
                CreatedAtUtc = now.AddDays(-90),
                Profile = new UserProfile { SchoolNumber = $"T-{1000 + i}", Department = "College of Computing", Phone = $"0917000{1000 + i}" }
            }).Entity);
        }

        var students = new List<AppUser>();
        var home = sections.First(s => s.ProgramId == programs[0].Id && s.YearLevel == 2 && s.Name == "A");
        for (var i = 0; i < StudentNames.Length; i++)
        {
            var parts = StudentNames[i].Split(' ');
            students.Add(db.Users.Add(new AppUser
            {
                Email = $"student{i + 1}@local.com",
                PasswordHash = passwords.Hash(StudentPassword),
                FirstName = parts[0],
                LastName = parts[1],
                Role = UserRole.Student,
                IsActive = true,
                CreatedAtUtc = now.AddDays(-80 + i),
                LastLoginAtUtc = i % 3 == 0 ? now.AddHours(-i - 1) : null,
                Profile = new UserProfile
                {
                    SchoolNumber = $"2024-{10000 + i}",
                    Phone = $"0918000{2000 + i}",
                    YearLevel = 2,
                    ProgramId = programs[0].Id,
                    SectionId = home.Id
                }
            }).Entity);
        }
        db.SaveChanges();

        var subjects = new List<Subject>();
        foreach (var seed in Subjects)
        {
            var subject = db.Subjects.FirstOrDefault(s => s.TermId == term.Id && s.Code == seed.Code);
            if (subject is null)
            {
                var meetings = new List<ClassMeeting>
                {
                    new() { Day = seed.Day, StartTime = new TimeOnly(seed.Hour, 0), EndTime = new TimeOnly(seed.Hour + 1, 30), Room = seed.Room }
                };
                if (seed.Day != DayOfWeek.Saturday)
                {
                    var second = seed.Day == DayOfWeek.Friday ? DayOfWeek.Saturday : seed.Day + 2;
                    meetings.Add(new ClassMeeting { Day = second, StartTime = new TimeOnly(seed.Hour, 0), EndTime = new TimeOnly(seed.Hour + 1, 30), Room = seed.Room });
                }
                subject = db.Subjects.Add(new Subject
                {
                    TermId = term.Id,
                    Code = seed.Code,
                    Name = seed.Name,
                    Units = seed.Units,
                    Color = seed.Color,
                    Description = $"{seed.Name} for the current term.",
                    TeacherId = teachers[seed.Teacher].Id,
                    Meetings = meetings
                }).Entity;
            }
            subjects.Add(subject);
        }
        db.SaveChanges();

        foreach (var student in students)
        {
            foreach (var subject in subjects)
            {
                db.Enrollments.Add(new Enrollment { StudentId = student.Id, SubjectId = subject.Id, EnrolledAtUtc = now.AddDays(-75) });
            }
        }
        db.SaveChanges();

        var taskCount = 0;
        for (var s = 0; s < students.Count; s++)
        {
            for (var t = 0; t < Tasks.Length; t++)
            {
                var seed = Tasks[t];
                var subject = subjects[(s + t) % subjects.Count];
                var due = now.Date.AddDays(seed.DueInDays + s % 3).AddHours(seed.Hour - 8);
                var done = seed.Status == WorkStatus.Done;
                var scored = done && seed.Type is WorkType.Activity or WorkType.Quiz or WorkType.Exam;
                var task = new TaskItem
                {
                    OwnerId = students[s].Id,
                    SubjectId = subject.Id,
                    Title = seed.Title,
                    Description = $"{seed.Title} for {subject.Name}.",
                    Type = seed.Type,
                    Priority = seed.Priority,
                    Status = seed.Status,
                    DueAtUtc = due,
                    ReminderAtUtc = seed.Status == WorkStatus.Done ? null : due.AddHours(-12),
                    EstimatedMinutes = 30 + 30 * ((s + t) % 4),
                    AssignedById = seed.FromTeacher ? subject.TeacherId : null,
                    CreatedAtUtc = now.AddDays(-10),
                    UpdatedAtUtc = now.AddDays(-1),
                    CompletedAtUtc = done ? due.AddDays(-1) : null,
                    Score = scored ? 70 + (s * 3 + t) % 30 : null,
                    MaxScore = scored ? 100 : null
                };
                for (var i = 0; i < seed.Steps.Length; i++)
                {
                    task.Subtasks.Add(new SubtaskItem
                    {
                        Title = seed.Steps[i],
                        SortOrder = i,
                        IsDone = done || (seed.Status == WorkStatus.InProgress && i == 0)
                    });
                }
                db.Tasks.Add(task);
                taskCount++;
            }
        }
        db.SaveChanges();

        var events = new (string Title, string Description, int Days, int Hour, string Location)[]
        {
            ("Midterm Week", "Exams for all subjects.", 7, 8, "Main Building"),
            ("Programming Contest", "Team contest open to every program.", 12, 9, "Computer Lab 1"),
            ("Career Talk", "Alumni share their first jobs in tech.", 4, 14, "Auditorium"),
            ("Enrollment Deadline", "Last day to change subjects.", 2, 17, "Registrar"),
            ("Intramurals Opening", "Opening parade and games.", 20, 8, "School Grounds")
        };
        foreach (var e in events)
        {
            var start = now.Date.AddDays(e.Days).AddHours(e.Hour - 8);
            db.Events.Add(new SchoolEvent { Title = e.Title, Description = e.Description, StartsAtUtc = start, EndsAtUtc = start.AddHours(2), Location = e.Location, CreatedById = admin.Id });
        }

        db.ActivityLogs.Add(new ActivityLog { UserId = admin.Id, Action = "Create", EntityType = "Mock Data", Details = "Loaded the mock data.", CreatedAtUtc = now });
        db.SaveChanges();

        return $"Mock data loaded: {programs.Length} programs, {sections.Count} sections, {subjects.Count} subjects, {teachers.Count} teachers, {students.Count} students, {taskCount} tasks, {events.Length} events.\n"
            + $"Teachers: teacher1@local.com to teacher{teachers.Count}@local.com with {TeacherPassword}. Students: student1@local.com to student{students.Count}@local.com with {StudentPassword}.";
    }

    private static AcademicProgram ProgramFor(AppDbContext db, string code, string name) =>
        db.Programs.FirstOrDefault(p => p.Code == code) ?? db.Programs.Add(new AcademicProgram { Code = code, Name = name }).Entity;
}
