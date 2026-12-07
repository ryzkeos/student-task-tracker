using System.Data;
using Microsoft.EntityFrameworkCore;

namespace StudentTaskTracker.Data;

public static class SchemaUpgrade
{
    private static readonly string[] Tables =
    {
        """
        CREATE TABLE IF NOT EXISTS ClassAssignments (
            Id INTEGER NOT NULL CONSTRAINT PK_ClassAssignments PRIMARY KEY AUTOINCREMENT,
            SubjectId INTEGER NOT NULL REFERENCES Subjects(Id) ON DELETE CASCADE,
            AssignedById INTEGER NULL REFERENCES Users(Id) ON DELETE SET NULL,
            Title TEXT NOT NULL,
            Description TEXT NULL,
            LinkUrl TEXT NULL,
            Type TEXT NOT NULL,
            Priority TEXT NOT NULL,
            DueAtUtc TEXT NOT NULL,
            MaxScore REAL NULL,
            CreatedAtUtc TEXT NOT NULL
        )
        """,
        "CREATE INDEX IF NOT EXISTS IX_ClassAssignments_SubjectId ON ClassAssignments (SubjectId)"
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
        ("Tasks", "LinkUrl", "TEXT NULL"),
        ("Tasks", "ClassAssignmentId", "INTEGER NULL REFERENCES ClassAssignments(Id) ON DELETE SET NULL")
    };

    public static void Run(AppDbContext db)
    {
        foreach (var statement in Tables) db.Database.ExecuteSqlRaw(statement);

        foreach (var group in Columns.GroupBy(c => c.Table))
        {
            var existing = ColumnsOf(db, group.Key);
            foreach (var (table, column, definition) in group)
            {
                if (existing.Contains(column)) continue;
                db.Database.ExecuteSqlRaw($"ALTER TABLE {table} ADD COLUMN {column} {definition}");
            }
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
