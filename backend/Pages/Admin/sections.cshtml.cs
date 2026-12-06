using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class SectionsModel(AppDbContext db, ActivityLogger logger) : PageModel
{
    [BindProperty]
    public SectionInput Input { get; set; } = new();

    public List<Section> Items { get; private set; } = new();
    public List<SelectListItem> ProgramOptions { get; private set; } = new();
    public List<SelectListItem> YearOptions { get; } = SelectOptions.Years();

    public class SectionInput
    {
        [Required(ErrorMessage = "Pick a program.")]
        public int? ProgramId { get; set; }

        [Range(1, 6, ErrorMessage = "Pick a year from 1 to 6.")]
        public int YearLevel { get; set; } = 1;

        [Required(ErrorMessage = "Enter a section name.")]
        [StringLength(40, ErrorMessage = "Use 40 characters or less.")]
        public string Name { get; set; } = "";
    }

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadAsync();
        var name = Input.Name.Trim().ToUpperInvariant();
        if (Input.ProgramId is not null && ProgramOptions.All(o => o.Value != Input.ProgramId.ToString()))
            ModelState.AddModelError("Input.ProgramId", "Pick a program from the list.");
        else if (await db.Sections.AnyAsync(s => s.ProgramId == Input.ProgramId && s.YearLevel == Input.YearLevel && s.Name == name))
            ModelState.AddModelError("Input.Name", "This section already exists.");
        if (!ModelState.IsValid) return Page();

        var item = new Section { ProgramId = Input.ProgramId!.Value, YearLevel = Input.YearLevel, Name = name };
        db.Sections.Add(item);
        await db.SaveChangesAsync();
        await logger.LogAsync(User.Id(), "Create", "Section", item.Id, name);
        TempData["toast"] = "Section added.";
        return LocalRedirect("/admin/sections");
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var item = await db.Sections.FirstOrDefaultAsync(s => s.Id == id);
        if (item is not null && await db.Profiles.AnyAsync(p => p.SectionId == id))
        {
            TempData["toast_kind"] = "error";
            TempData["toast"] = "Move the students of this section first.";
        }
        else if (item is not null)
        {
            db.Sections.Remove(item);
            await db.SaveChangesAsync();
            await logger.LogAsync(User.Id(), "Delete", "Section", id, item.Name);
            TempData["toast"] = "Section deleted.";
        }
        return LocalRedirect("/admin/sections");
    }

    private async Task LoadAsync()
    {
        Items = await db.Sections.AsNoTracking().Include(s => s.Program)
            .OrderBy(s => s.Program!.Code).ThenBy(s => s.YearLevel).ThenBy(s => s.Name).ToListAsync();
        ProgramOptions = await SelectOptions.ProgramsAsync(db, false);
        ProgramOptions.Insert(0, new SelectListItem("Select Program", ""));
    }
}
