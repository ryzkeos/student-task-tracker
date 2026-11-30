using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Rendering;
using StudentTaskTracker.Data;
using Microsoft.EntityFrameworkCore;

namespace StudentTaskTracker.Services;

public static class SelectOptions
{
    public static string Humanize(string value) => Regex.Replace(value, "(?<=[a-z])(?=[A-Z])", " ");

    public static List<SelectListItem> FromEnum<T>(bool withAny = false, string anyLabel = "Any") where T : struct, Enum
    {
        var items = new List<SelectListItem>();
        if (withAny) items.Add(new SelectListItem(anyLabel, ""));
        items.AddRange(Enum.GetNames<T>().Select(n => new SelectListItem(Humanize(n), n)));
        return items;
    }

    public static List<SelectListItem> Days() =>
        Enum.GetNames<DayOfWeek>().Select(n => new SelectListItem(n, n)).ToList();

    public static List<SelectListItem> Years() =>
        Enumerable.Range(1, 6).Select(y => new SelectListItem($"Year {y}", y.ToString())).ToList();

    public static List<SelectListItem> Colors() => new()
    {
        new("Blue", "#4f8cff"),
        new("Teal", "#1fb5a3"),
        new("Green", "#4cb26e"),
        new("Amber", "#e0a43a"),
        new("Orange", "#e8743b"),
        new("Red", "#e0584f"),
        new("Pink", "#d9609c"),
        new("Purple", "#8b6fe0")
    };

    public static async Task<List<SelectListItem>> ProgramsAsync(AppDbContext db, bool withBlank = true)
    {
        var items = new List<SelectListItem>();
        if (withBlank) items.Add(new SelectListItem("None", ""));
        var rows = await db.Programs.AsNoTracking().OrderBy(p => p.Code).ToListAsync();
        items.AddRange(rows.Select(p => new SelectListItem($"{p.Code} {p.Name}", p.Id.ToString())));
        return items;
    }

    public static async Task<List<SelectListItem>> SectionsAsync(AppDbContext db, bool withBlank = true)
    {
        var items = new List<SelectListItem>();
        if (withBlank) items.Add(new SelectListItem("None", ""));
        var rows = await db.Sections.AsNoTracking().Include(s => s.Program)
            .OrderBy(s => s.Program!.Code).ThenBy(s => s.YearLevel).ThenBy(s => s.Name).ToListAsync();
        items.AddRange(rows.Select(s => new SelectListItem($"{s.Program!.Code} {s.YearLevel}-{s.Name}", s.Id.ToString())));
        return items;
    }

    public static async Task<List<SelectListItem>> TermsAsync(AppDbContext db, bool withBlank = false)
    {
        var items = new List<SelectListItem>();
        if (withBlank) items.Add(new SelectListItem("Any", ""));
        var rows = await db.Terms.AsNoTracking().OrderByDescending(t => t.StartDate).ToListAsync();
        items.AddRange(rows.Select(t => new SelectListItem(t.Name, t.Id.ToString())));
        return items;
    }
}
