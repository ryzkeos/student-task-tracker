using System.Data;
using Microsoft.EntityFrameworkCore;

namespace StudentTaskTracker.Data;

public static class SchemaUpgrade
{
    private static readonly (string Table, string Column, string Definition)[] Columns =
    {
        ("Profiles", "AvatarFileName", "TEXT NULL"),
        ("Profiles", "AvatarOriginalName", "TEXT NULL"),
        ("Profiles", "AvatarSize", "INTEGER NULL"),
        ("Subjects", "ProgramId", "INTEGER NULL REFERENCES Programs(Id) ON DELETE SET NULL"),
        ("Subjects", "YearLevel", "INTEGER NULL")
    };

    public static void Run(AppDbContext db)
    {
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
