using System.Data;
using Microsoft.EntityFrameworkCore;

namespace StudentTaskTracker.Data;

public static class SchemaUpgrade
{
    private static readonly (string Column, string Type)[] ProfileColumns =
    {
        ("AvatarFileName", "TEXT"),
        ("AvatarOriginalName", "TEXT"),
        ("AvatarSize", "INTEGER")
    };

    public static void Run(AppDbContext db)
    {
        var connection = db.Database.GetDbConnection();
        var wasOpen = connection.State == ConnectionState.Open;
        if (!wasOpen) connection.Open();

        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA table_info('Profiles')";
            using var reader = command.ExecuteReader();
            while (reader.Read()) existing.Add(reader.GetString(1));
        }
        if (!wasOpen) connection.Close();

        foreach (var (column, type) in ProfileColumns)
        {
            if (existing.Contains(column)) continue;
            db.Database.ExecuteSqlRaw($"ALTER TABLE Profiles ADD COLUMN {column} {type} NULL");
        }
    }
}
