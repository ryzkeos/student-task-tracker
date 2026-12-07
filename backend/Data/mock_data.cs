using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Data;

public static class MockData
{
    public const string TeacherPassword = "Teacher123";
    public const string StudentPassword = "Student123";
    private const int StudentTotal = 40;

    private static readonly string[] FirstNames =
    {
        "Maria", "Jose", "Ana", "Miguel", "Sofia", "Carlo", "Bea", "Luis", "Paolo", "Isabel",
        "Gabriel", "Camille", "Rafael", "Andrea", "Daniel", "Katrina", "Marco", "Patricia", "Nathan", "Angela"
    };

    private static readonly string[] LastNames =
    {
        "Santos", "Reyes", "Cruz", "Garcia", "Mendoza", "Bautista", "Villanueva", "Ramos", "Torres", "Flores",
        "Castillo", "Rivera", "Lim", "Tan", "Gonzales", "Lopez", "Perez", "Fernandez", "Alvarez", "Mercado"
    };

    private static readonly string[] TeacherNames =
    {
        "Elena Navarro", "Ramon Dizon", "Liza Aquino", "Victor Salazar", "Carmen Pascual", "Joel Domingo"
    };

    private record SubjectSeed(string Code, string Name, int Units, string Color, int Teacher, string? Program, int? Year, DayOfWeek Day, int Hour, string Room);

    private static readonly SubjectSeed[] Subjects =
    {
        new("ITP101", "Introduction to Programming", 3, "#4f8cff", 0, "BSIT", 1, DayOfWeek.Monday, 8, "Lab 1"),
        new("ITC101", "Computing Fundamentals", 3, "#1fb5a3", 3, "BSIT", 1, DayOfWeek.Tuesday, 10, "Room 101"),
        new("DSA201", "Data Structures and Algorithms", 3, "#8b6fe0", 0, "BSIT", 2, DayOfWeek.Wednesday, 8, "Lab 1"),
        new("DBS201", "Database Systems", 3, "#4cb26e", 1, "BSIT", 2, DayOfWeek.Thursday, 10, "Room 204"),
        new("WEB201", "Web Development", 3, "#e0a43a", 2, "BSIT", 2, DayOfWeek.Friday, 13, "Lab 2"),
        new("NET201", "Computer Networks", 3, "#d9609c", 3, "BSIT", 2, DayOfWeek.Monday, 13, "Room 310"),
        new("CSP101", "Programming Logic", 3, "#4f8cff", 4, "BSCS", 1, DayOfWeek.Tuesday, 8, "Lab 3"),
        new("MTH101", "Calculus", 3, "#e8743b", 5, "BSCS", 1, DayOfWeek.Wednesday, 10, "Room 105"),
        new("ALG201", "Design of Algorithms", 3, "#8b6fe0", 4, "BSCS", 2, DayOfWeek.Thursday, 8, "Lab 3"),
        new("MTH201", "Discrete Mathematics", 3, "#e0584f", 5, "BSCS", 2, DayOfWeek.Friday, 8, "Room 105"),
        new("OSY201", "Operating Systems", 3, "#1fb5a3", 1, "BSCS", 2, DayOfWeek.Monday, 10, "Room 208"),
        new("ISF101", "Information Systems Fundamentals", 3, "#4cb26e", 2, "BSIS", 1, DayOfWeek.Tuesday, 13, "Room 112"),
        new("ACC101", "Basic Accounting", 3, "#e0a43a", 5, "BSIS", 1, DayOfWeek.Thursday, 13, "Room 115"),
        new("SAD201", "Systems Analysis and Design", 3, "#d9609c", 3, "BSIS", 2, DayOfWeek.Wednesday, 13, "Room 215"),
        new("ERP201", "Enterprise Systems", 3, "#e8743b", 2, "BSIS", 2, DayOfWeek.Friday, 10, "Lab 4"),
        new("PE101", "Physical Education", 2, "#4cb26e", 4, null, null, DayOfWeek.Saturday, 9, "Gym"),
        new("GEN101", "Ethics", 3, "#8b6fe0", 5, null, null, DayOfWeek.Saturday, 13, "Room 301")
    };

    private record TaskSeed(string Title, WorkType Type, WorkPriority Priority, WorkStatus Status, int DueInDays, int Hour, string[] Steps);

    private static readonly TaskSeed[] PersonalTasks =
    {
        new("Linked list implementation", WorkType.Project, WorkPriority.High, WorkStatus.InProgress, 5, 17, new[] { "Define the node class", "Write append and remove", "Test with sample input" }),
        new("Portfolio landing page", WorkType.Project, WorkPriority.High, WorkStatus.Todo, 9, 23, new[] { "Sketch the layout", "Build the HTML", "Add responsive styles" }),
        new("Read chapter 5", WorkType.Reading, WorkPriority.Low, WorkStatus.Done, -3, 18, Array.Empty<string>()),
        new("Problem set 4", WorkType.Assignment, WorkPriority.Medium, WorkStatus.Todo, -1, 12, new[] { "Do items 1 to 5", "Do items 6 to 10" }),
        new("Midterm exam review", WorkType.Exam, WorkPriority.High, WorkStatus.InProgress, 7, 8, new[] { "Collect past quizzes", "Make a reviewer", "Group study" }),
        new("Lab activity write up", WorkType.Activity, WorkPriority.Medium, WorkStatus.Done, -6, 15, Array.Empty<string>()),
        new("Fitness log", WorkType.Other, WorkPriority.Low, WorkStatus.Todo, 3, 20, Array.Empty<string>()),
        new("Group study session", WorkType.Other, WorkPriority.Medium, WorkStatus.Todo, 2, 16, new[] { "Pick a topic", "Book a room" }),
        new("Practice quiz", WorkType.Quiz, WorkPriority.Medium, WorkStatus.Done, -9, 10, Array.Empty<string>()),
        new("Research notes", WorkType.Reading, WorkPriority.Low, WorkStatus.InProgress, 11, 21, new[] { "Find three sources", "Write a summary" })
    };

    private record ClassWorkSeed(string Title, WorkType Type, WorkPriority Priority, int DueInDays, int Hour, double? MaxScore);

    private static readonly ClassWorkSeed[] ClassWork =
    {
        new("Quiz 1", WorkType.Quiz, WorkPriority.Medium, -12, 9, 20),
        new("Problem Set", WorkType.Assignment, WorkPriority.Medium, -4, 17, 50),
        new("Midterm Exam", WorkType.Exam, WorkPriority.High, 7, 8, 100),
        new("Project Proposal", WorkType.Project, WorkPriority.High, 14, 23, 100),
        new("Lab Activity", WorkType.Activity, WorkPriority.Low, 3, 15, 30)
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
            db.Terms.Add(new Term { Name = $"Second Semester {today.Year}-{today.Year + 1}", StartDate = today.AddDays(75), EndDate = today.AddDays(215) });
            db.SaveChanges();
        }

        var teacherHash = passwords.Hash(TeacherPassword);
        var studentHash = passwords.Hash(StudentPassword);

        var teachers = new List<AppUser>();
        for (var i = 0; i < TeacherNames.Length; i++)
        {
            var parts = TeacherNames[i].Split(' ');
            teachers.Add(db.Users.Add(new AppUser
            {
                Email = $"teacher{i + 1}@local.com",
                PasswordHash = teacherHash,
                FirstName = parts[0],
                LastName = parts[1],
                Role = UserRole.Teacher,
                IsActive = true,
                CreatedAtUtc = now.AddDays(-90),
                LastLoginAtUtc = now.AddHours(-(i * 5 + 2)),
                Profile = new UserProfile { SchoolNumber = $"T-{1000 + i}", Department = "College of Computing", Phone = $"0917000{1000 + i}" }
            }).Entity);
        }

        var students = new List<AppUser>();
        for (var i = 0; i < StudentTotal; i++)
        {
            var program = programs[i % programs.Length];
            var year = 1 + (i / programs.Length) % 2;
            var letter = (i / 6) % 2 == 0 ? "A" : "B";
            var section = sections.First(s => s.ProgramId == program.Id && s.YearLevel == year && s.Name == letter);
            students.Add(db.Users.Add(new AppUser
            {
                Email = $"student{i + 1}@local.com",
                PasswordHash = studentHash,
                FirstName = FirstNames[i % FirstNames.Length],
                LastName = LastNames[(i / FirstNames.Length + i * 3) % LastNames.Length],
                Role = UserRole.Student,
                IsActive = i != StudentTotal - 1,
                CreatedAtUtc = now.AddDays(-80 + i),
                LastLoginAtUtc = i % 5 == 4 ? null : now.AddHours(-(i * 3 + 1)),
                Profile = new UserProfile
                {
                    SchoolNumber = $"{(year == 1 ? 2026 : 2025)}-{10000 + i}",
                    Phone = $"0918000{2000 + i}",
                    YearLevel = year,
                    ProgramId = program.Id,
                    SectionId = section.Id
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
                var programId = seed.Program is null ? (int?)null : programs.First(p => p.Code == seed.Program).Id;
                var targets = programId is null || seed.Year is null
                    ? new List<Section?> { null }
                    : sections.Where(x => x.ProgramId == programId && x.YearLevel == seed.Year).OrderBy(x => x.Name).Cast<Section?>().ToList();
                var meetings = new List<ClassMeeting>();
                for (var t = 0; t < targets.Count; t++)
                {
                    var hour = seed.Hour + t * 2;
                    var section = targets[t];
                    meetings.Add(new ClassMeeting { Day = seed.Day, StartTime = new TimeOnly(hour, 0), EndTime = new TimeOnly(hour + 1, 30), Room = seed.Room, SectionId = section?.Id });
                    if (seed.Day != DayOfWeek.Saturday)
                    {
                        var second = seed.Day == DayOfWeek.Friday ? DayOfWeek.Saturday : seed.Day + 2;
                        meetings.Add(new ClassMeeting { Day = second, StartTime = new TimeOnly(hour, 0), EndTime = new TimeOnly(hour + 1, 30), Room = seed.Room, SectionId = section?.Id });
                    }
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
                    ProgramId = seed.Program is null ? null : programs.First(p => p.Code == seed.Program).Id,
                    YearLevel = seed.Year,
                    Meetings = meetings
                }).Entity;
            }
            subjects.Add(subject);
        }
        db.SaveChanges();

        foreach (var subject in subjects)
        {
            if (subject.TeacherId is not int teacherId) continue;
            var sectionIds = db.Meetings.Where(m => m.SubjectId == subject.Id && m.SectionId != null)
                .Select(m => m.SectionId!.Value).Distinct().ToList();
            foreach (var sectionId in sectionIds)
            {
                if (db.TeachingLoads.Any(l => l.TeacherId == teacherId && l.SubjectId == subject.Id && l.SectionId == sectionId)) continue;
                db.TeachingLoads.Add(new TeachingLoad { TeacherId = teacherId, SubjectId = subject.Id, SectionId = sectionId });
            }
        }
        db.SaveChanges();

        var enrolled = new Dictionary<int, List<Subject>>();
        var roster = subjects.ToDictionary(s => s.Id, _ => new List<int>());
        var enrollmentCount = 0;
        for (var si = 0; si < students.Count; si++)
        {
            var profile = students[si].Profile!;
            var mine = new List<Subject>();
            for (var k = 0; k < subjects.Count; k++)
            {
                var subject = subjects[k];
                if (subject.ProgramId is not null && subject.ProgramId != profile.ProgramId) continue;
                if (subject.YearLevel is not null && subject.YearLevel != profile.YearLevel) continue;
                if ((si + k) % 13 == 0) continue;
                db.Enrollments.Add(new Enrollment { StudentId = students[si].Id, SubjectId = subject.Id, EnrolledAtUtc = now.AddDays(-75) });
                mine.Add(subject);
                roster[subject.Id].Add(students[si].Id);
                enrollmentCount++;
            }
            enrolled[students[si].Id] = mine;
        }
        db.SaveChanges();

        var taskCount = 0;
        for (var si = 0; si < students.Count; si++)
        {
            var mine = enrolled[students[si].Id];
            if (mine.Count == 0) continue;
            var count = 4 + si % 4;
            for (var t = 0; t < count; t++)
            {
                var seed = PersonalTasks[(si + t) % PersonalTasks.Length];
                var subject = mine[(si + t) % mine.Count];
                var due = now.Date.AddDays(seed.DueInDays + si % 3).AddHours(seed.Hour - 8);
                var done = seed.Status == WorkStatus.Done;
                var scored = done && seed.Type is WorkType.Activity or WorkType.Quiz or WorkType.Exam;
                var task = new TaskItem
                {
                    OwnerId = students[si].Id,
                    SubjectId = subject.Id,
                    Title = seed.Title,
                    Description = $"{seed.Title} for {subject.Name}.",
                    Type = seed.Type,
                    Priority = seed.Priority,
                    Status = seed.Status,
                    DueAtUtc = due,
                    ReminderAtUtc = done ? null : due.AddHours(-12),
                    EstimatedMinutes = 30 + 30 * ((si + t) % 4),
                    CreatedAtUtc = now.AddDays(-10),
                    UpdatedAtUtc = now.AddDays(-1),
                    CompletedAtUtc = done ? due.AddDays(-1) : null,
                    Score = scored ? 70 + (si * 3 + t) % 30 : null,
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

        var assignments = new List<(ClassAssignment Assignment, int Count)>();
        for (var k = 0; k < subjects.Count; k++)
        {
            var subject = subjects[k];
            var ids = roster[subject.Id];
            if (ids.Count == 0) continue;
            for (var n = 0; n < 3; n++)
            {
                var seed = ClassWork[(k + n) % ClassWork.Length];
                var due = now.Date.AddDays(seed.DueInDays).AddHours(seed.Hour - 8);
                var past = due < now;
                var assignment = new ClassAssignment
                {
                    SubjectId = subject.Id,
                    AssignedById = subject.TeacherId,
                    Title = $"{seed.Title} {subject.Code}",
                    Description = seed.Type == WorkType.Exam
                        ? $"Review the lessons covered so far in {subject.Name}. Bring a pen and your school ID."
                        : $"Open the link and answer the {seed.Title.ToLowerInvariant()} for {subject.Name}. Mark this task done when you finish.",
                    LinkUrl = seed.Type == WorkType.Exam ? null : $"https://example.com/{subject.Code.ToLowerInvariant()}/{seed.Type.ToString().ToLowerInvariant()}",
                    Type = seed.Type,
                    Priority = seed.Priority,
                    DueAtUtc = due,
                    MaxScore = seed.MaxScore,
                    CreatedAtUtc = now.AddDays(Math.Min(seed.DueInDays, 0) - 8)
                };
                db.ClassAssignments.Add(assignment);

                for (var j = 0; j < ids.Count; j++)
                {
                    var task = TaskService.ForStudent(assignment, ids[j], assignment.CreatedAtUtc);
                    var pick = (j + k + n) % 5;
                    task.Status = past
                        ? (pick <= 2 ? WorkStatus.Done : pick == 3 ? WorkStatus.InProgress : WorkStatus.Todo)
                        : (pick == 0 ? WorkStatus.InProgress : pick == 1 && j % 4 == 0 ? WorkStatus.Done : WorkStatus.Todo);
                    task.UpdatedAtUtc = now.AddDays(-1);
                    if (task.Status == WorkStatus.Done)
                    {
                        task.CompletedAtUtc = past ? due.AddHours(-6) : now.AddDays(-1);
                        if (seed.MaxScore is double max) task.Score = Math.Round(max * (60 + (j * 7 + k * 3 + n) % 40) / 100.0, 1);
                    }
                    else
                    {
                        task.ReminderAtUtc = due.AddHours(-12);
                    }
                    db.Tasks.Add(task);
                    taskCount++;
                }
                assignments.Add((assignment, ids.Count));
            }
        }
        db.SaveChanges();

        var events = new (string Title, string Description, int Days, int Hour, string Location, int Creator)[]
        {
            ("Midterm Week", "Exams for all subjects.", 7, 8, "Main Building", 0),
            ("Programming Contest", "Team contest open to every program.", 12, 9, "Computer Lab 1", 1),
            ("Career Talk", "Alumni share their first jobs in tech.", 4, 14, "Auditorium", 0),
            ("Enrollment Deadline", "Last day to change subjects.", 2, 17, "Registrar", 0),
            ("Intramurals Opening", "Opening parade and games.", 20, 8, "School Grounds", 0),
            ("Research Forum", "Seniors present their capstone work.", 9, 13, "Room 301", 2),
            ("Hackathon", "A 24 hour build with prizes.", 16, 9, "Computer Lab 2", 1),
            ("Library Orientation", "How to find books and journals.", 3, 10, "Library", 0),
            ("Parent Teacher Meeting", "Progress talks for every section.", 25, 9, "Main Building", 0),
            ("Semester Break", "No classes for one week.", 61, 0, "Campus", 0)
        };
        foreach (var e in events)
        {
            var start = now.Date.AddDays(e.Days).AddHours(e.Hour - 8);
            db.Events.Add(new SchoolEvent
            {
                Title = e.Title,
                Description = e.Description,
                StartsAtUtc = start,
                EndsAtUtc = start.AddHours(2),
                Location = e.Location,
                CreatedById = e.Creator == 0 ? admin.Id : teachers[e.Creator - 1].Id
            });
        }

        foreach (var teacher in teachers)
            db.ActivityLogs.Add(new ActivityLog { UserId = admin.Id, Action = "Create", EntityType = "User", EntityId = teacher.Id, Details = $"{teacher.Email} as Teacher", CreatedAtUtc = teacher.CreatedAtUtc });
        foreach (var student in students)
            db.ActivityLogs.Add(new ActivityLog { UserId = student.Id, Action = "Register", EntityType = "User", EntityId = student.Id, CreatedAtUtc = student.CreatedAtUtc });
        foreach (var (assignment, count) in assignments)
            db.ActivityLogs.Add(new ActivityLog { UserId = assignment.AssignedById, Action = "Assign", EntityType = "Assignment", EntityId = assignment.Id, Details = $"{assignment.Title} to {count} students", CreatedAtUtc = assignment.CreatedAtUtc });
        db.ActivityLogs.Add(new ActivityLog { UserId = admin.Id, Action = "Create", EntityType = "Mock Data", Details = "Loaded the mock data.", CreatedAtUtc = now });
        db.SaveChanges();

        return $"Mock data loaded: {programs.Length} programs, {sections.Count} sections, {subjects.Count} subjects, {teachers.Count} teachers, {students.Count} students (1 turned off), "
            + $"{enrollmentCount} enrollments, {assignments.Count} class assignments, {taskCount} tasks, {events.Length} events.\n"
            + $"Admin: {admin.Email}. Teachers: teacher1@local.com to teacher{teachers.Count}@local.com with {TeacherPassword}. "
            + $"Students: student1@local.com to student{students.Count}@local.com with {StudentPassword}.";
    }

    private static AcademicProgram ProgramFor(AppDbContext db, string code, string name) =>
        db.Programs.FirstOrDefault(p => p.Code == code) ?? db.Programs.Add(new AcademicProgram { Code = code, Name = name }).Entity;
}
