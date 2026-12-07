using System.Data;
using Microsoft.EntityFrameworkCore;

namespace StudentTaskTracker.Data;

public static class SchemaUpgrade
{
    private const string AssignmentColumns =
        """
        Id INTEGER NOT NULL CONSTRAINT PK_ClassAssignments PRIMARY KEY AUTOINCREMENT,
        SubjectId INTEGER NULL REFERENCES Subjects(Id) ON DELETE CASCADE,
        SectionId INTEGER NULL REFERENCES Sections(Id) ON DELETE SET NULL,
        AssignedById INTEGER NULL REFERENCES Users(Id) ON DELETE SET NULL,
        TargetUserId INTEGER NULL REFERENCES Users(Id) ON DELETE SET NULL,
        Title TEXT NOT NULL,
        Description TEXT NULL,
        LinkUrl TEXT NULL,
        Type TEXT NOT NULL,
        Priority TEXT NOT NULL,
        Origin TEXT NOT NULL DEFAULT 'Teacher',
        Audience TEXT NOT NULL DEFAULT 'Students',
        DueAtUtc TEXT NOT NULL,
        MaxScore REAL NULL,
        CreatedAtUtc TEXT NOT NULL
        """;

    private static readonly string[] Tables =
    {
        $"CREATE TABLE IF NOT EXISTS ClassAssignments ({AssignmentColumns})",
        "CREATE INDEX IF NOT EXISTS IX_ClassAssignments_SubjectId ON ClassAssignments (SubjectId)",
        """
        CREATE TABLE IF NOT EXISTS TeachingLoads (
            Id INTEGER NOT NULL CONSTRAINT PK_TeachingLoads PRIMARY KEY AUTOINCREMENT,
            TeacherId INTEGER NOT NULL REFERENCES Users(Id) ON DELETE CASCADE,
            SubjectId INTEGER NOT NULL REFERENCES Subjects(Id) ON DELETE CASCADE,
            SectionId INTEGER NOT NULL REFERENCES Sections(Id) ON DELETE CASCADE
        )
        """,
        "CREATE UNIQUE INDEX IF NOT EXISTS IX_TeachingLoads_TeacherId_SubjectId_SectionId ON TeachingLoads (TeacherId, SubjectId, SectionId)",
        "CREATE INDEX IF NOT EXISTS IX_TeachingLoads_SubjectId_SectionId ON TeachingLoads (SubjectId, SectionId)",
        """
        CREATE TABLE IF NOT EXISTS FileAttachments (
            Id INTEGER NOT NULL CONSTRAINT PK_FileAttachments PRIMARY KEY AUTOINCREMENT,
            ClassAssignmentId INTEGER NULL REFERENCES ClassAssignments(Id) ON DELETE CASCADE,
            TaskId INTEGER NULL REFERENCES Tasks(Id) ON DELETE CASCADE,
            UploadedById INTEGER NULL REFERENCES Users(Id) ON DELETE SET NULL,
            StoredName TEXT NOT NULL,
            OriginalName TEXT NOT NULL,
            Size INTEGER NOT NULL,
            CreatedAtUtc TEXT NOT NULL
        )
        """,
        "CREATE INDEX IF NOT EXISTS IX_FileAttachments_ClassAssignmentId ON FileAttachments (ClassAssignmentId)",
        "CREATE INDEX IF NOT EXISTS IX_FileAttachments_TaskId ON FileAttachments (TaskId)"
    };

    private static readonly (string Table, string Column, string Definition)[] Columns =
    {
        ("Profiles", "AvatarFileName", "TEXT NULL"),
        ("Profiles", "AvatarOriginalName", "TEXT NULL"),
        ("Profiles", "AvatarSize", "INTEGER NULL"),
        ("Subjects", "ProgramId", "INTEGER NULL REFERENCES Programs(Id) ON DELETE SET NULL"),
        ("Subjects", "YearLevel", "INTEGER NULL"),
        ("Meetings", "SectionId", "INTEGER NULL REFERENCES Sections(Id) ON DELETE SET NULL"),
        ("ClassAssignments", "LinkUrl", "TEXT NULL"),
        ("ClassAssignments", "SectionId", "INTEGER NULL REFERENCES Sections(Id) ON DELETE SET NULL"),
        ("ClassAssignments", "TargetUserId", "INTEGER NULL REFERENCES Users(Id) ON DELETE SET NULL"),
        ("ClassAssignments", "Origin", "TEXT NOT NULL DEFAULT 'Teacher'"),
        ("ClassAssignments", "Audience", "TEXT NOT NULL DEFAULT 'Students'"),
        ("Tasks", "LinkUrl", "TEXT NULL"),
        ("Tasks", "Notes", "TEXT NULL"),
        ("Tasks", "Origin", "TEXT NOT NULL DEFAULT 'Personal'"),
        ("Tasks", "ClassAssignmentId", "INTEGER NULL REFERENCES ClassAssignments(Id) ON DELETE SET NULL")
    };

    private static readonly string[] RebuildAssignments =
    {
        $"CREATE TABLE ClassAssignments_new ({AssignmentColumns})",
        """
        INSERT INTO ClassAssignments_new (Id, SubjectId, SectionId, AssignedById, TargetUserId, Title, Description, LinkUrl, Type, Priority, Origin, Audience, DueAtUtc, MaxScore, CreatedAtUtc)
        SELECT Id, SubjectId, SectionId, AssignedById, TargetUserId, Title, Description, LinkUrl, Type, Priority, Origin, Audience, DueAtUtc, MaxScore, CreatedAtUtc FROM ClassAssignments
        """,
        "DROP TABLE ClassAssignments",
        "ALTER TABLE ClassAssignments_new RENAME TO ClassAssignments",
        "CREATE INDEX IF NOT EXISTS IX_ClassAssignments_SubjectId ON ClassAssignments (SubjectId)"
    };

    private const string BackfillTaskOrigin =
        """
        UPDATE Tasks SET Origin = CASE WHEN (SELECT u.Role FROM Users u WHERE u.Id = Tasks.AssignedById) = 'Admin' THEN 'Admin' ELSE 'Teacher' END
        WHERE Origin = 'Personal' AND (AssignedById IS NOT NULL OR ClassAssignmentId IS NOT NULL)
        """;

    private const string BackfillAssignmentOrigin =
        """
        UPDATE ClassAssignments SET Origin = 'Admin'
        WHERE Origin = 'Teacher' AND (SELECT u.Role FROM Users u WHERE u.Id = ClassAssignments.AssignedById) = 'Admin'
        """;

    private const string BackfillLoads =
        """
        INSERT OR IGNORE INTO TeachingLoads (TeacherId, SubjectId, SectionId)
        SELECT DISTINCT s.TeacherId, s.Id, x.SectionId
        FROM Subjects s
        JOIN (
            SELECT SubjectId, SectionId FROM Meetings WHERE SectionId IS NOT NULL
            UNION
            SELECT e.SubjectId, p.SectionId FROM Enrollments e JOIN Profiles p ON p.UserId = e.StudentId
            WHERE p.SectionId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM Meetings m WHERE m.SubjectId = e.SubjectId AND m.SectionId IS NOT NULL)
        ) x ON x.SubjectId = s.Id
        WHERE s.TeacherId IS NOT NULL
        """;

    public static void Run(AppDbContext db)
    {
        var loadsExisted = TableExists(db, "TeachingLoads");

        foreach (var statement in Tables) db.Database.ExecuteSqlRaw(statement);

        var added = new HashSet<string>();
        foreach (var group in Columns.GroupBy(c => c.Table))
        {
            var existing = ColumnsOf(db, group.Key);
            foreach (var (table, column, definition) in group)
            {
                if (existing.Contains(column)) continue;
                db.Database.ExecuteSqlRaw($"ALTER TABLE {table} ADD COLUMN {column} {definition}");
                added.Add($"{table}.{column}");
            }
        }

        RelaxAssignmentSubject(db);

        if (added.Contains("Tasks.Origin")) db.Database.ExecuteSqlRaw(BackfillTaskOrigin);
        if (added.Contains("ClassAssignments.Origin")) db.Database.ExecuteSqlRaw(BackfillAssignmentOrigin);
        if (!loadsExisted) db.Database.ExecuteSqlRaw(BackfillLoads);
    }

    private static void RelaxAssignmentSubject(AppDbContext db)
    {
        var connection = db.Database.GetDbConnection();
        var wasOpen = connection.State == ConnectionState.Open;
        if (!wasOpen) connection.Open();
        try
        {
            var needsRebuild = false;
            using (var command = connection.CreateCommand())
            {
                command.CommandText = "PRAGMA table_info('ClassAssignments')";
                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    if (string.Equals(reader.GetString(1), "SubjectId", StringComparison.OrdinalIgnoreCase) && reader.GetInt32(3) == 1)
                        needsRebuild = true;
                }
            }
            if (!needsRebuild) return;

            Execute(connection, "PRAGMA foreign_keys = OFF", null);
            try
            {
                using var transaction = connection.BeginTransaction();
                foreach (var statement in RebuildAssignments) Execute(connection, statement, transaction);
                transaction.Commit();
            }
            finally
            {
                Execute(connection, "PRAGMA foreign_keys = ON", null);
            }
        }
        finally
        {
            if (!wasOpen) connection.Close();
        }
    }

    private static void Execute(IDbConnection connection, string sql, IDbTransaction? transaction)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Transaction = transaction;
        command.ExecuteNonQuery();
    }

    private static bool TableExists(AppDbContext db, string table)
    {
        var connection = db.Database.GetDbConnection();
        var wasOpen = connection.State == ConnectionState.Open;
        if (!wasOpen) connection.Open();
        try
        {
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = $name";
            var parameter = command.CreateParameter();
            parameter.ParameterName = "$name";
            parameter.Value = table;
            command.Parameters.Add(parameter);
            return Convert.ToInt32(command.ExecuteScalar()) > 0;
        }
        finally
        {
            if (!wasOpen) connection.Close();
        }
    }

    private static HashSet<string> ColumnsOf(AppDbContext db, string table)
    {
        var connection = db.Database.GetDbConnection();
        var wasOpen = connection.State == ConnectionState.Open;
        if (!wasOpen) connection.Open();

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var command = connection.CreateCommand())
        {
            command.CommandText = $"PRAGMA table_info('{table}')";
            using var reader = command.ExecuteReader();
            while (reader.Read()) names.Add(reader.GetString(1));
        }
        if (!wasOpen) connection.Close();
        return names;
    }
}
