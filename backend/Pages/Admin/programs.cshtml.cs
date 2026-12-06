using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class ProgramsModel(AppDbContext db, ActivityLogger logger) : PageModel
{
    [BindProperty]
    public ProgramInput Input { get; set; } = new();

    public List<AcademicProgram> Items { get; private set; } = new();

    public class ProgramInput
    {
        [Required(ErrorMessage = "Enter a code.")]
        [StringLength(20, ErrorMessage = "Use 20 characters or less.")]
        public string Code { get; set; } = "";

        [Required(ErrorMessage = "Enter a name.")]
        [StringLength(120, ErrorMessage = "Use 120 characters or less.")]
        public string Name { get; set; } = "";
    }

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadAsync();
        var code = Input.Code.Trim().ToUpperInvariant();
        if (await db.Programs.AnyAsync(p => p.Code == code)) ModelState.AddModelError("Input.Code", "This code already exists.");
        if (!ModelState.IsValid) return Page();

        var item = new AcademicProgram { Code = code, Name = Input.Name.Trim() };
        db.Programs.Add(item);
        await db.SaveChangesAsync();
        await logger.LogAsync(User.Id(), "Create", "Program", item.Id, code);
        TempData["toast"] = "Program added.";
        return LocalRedirect("/admin/programs");
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var item = await db.Programs.FirstOrDefaultAsync(p => p.Id == id);
        if (item is null) return LocalRedirect("/admin/programs");
        if (await db.Sections.AnyAsync(s => s.ProgramId == id))
        {
            TempData["toast_kind"] = "error";
            TempData["toast"] = "Delete the sections of this program first.";
            return LocalRedirect("/admin/programs");
        }
        if (await db.Profiles.AnyAsync(p => p.ProgramId == id))
        {
            TempData["toast_kind"] = "error";
            TempData["toast"] = "Move the students of this program first.";
            return LocalRedirect("/admin/programs");
        }
        db.Programs.Remove(item);
        await db.SaveChangesAsync();
        await logger.LogAsync(User.Id(), "Delete", "Program", id, item.Code);
        TempData["toast"] = "Program deleted.";
        return LocalRedirect("/admin/programs");
    }

    private async Task LoadAsync() => Items = await db.Programs.AsNoTracking().OrderBy(p => p.Code).ToListAsync();
}
