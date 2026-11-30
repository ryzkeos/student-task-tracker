using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class TermsModel(AppDbContext db, ActivityLogger logger) : PageModel
{
    [BindProperty]
    public TermInput Input { get; set; } = new();

    public List<Term> Items { get; private set; } = new();

    public class TermInput
    {
        [Required(ErrorMessage = "Enter a name.")]
        [StringLength(60, ErrorMessage = "Use 60 characters or less.")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Pick a start date.")]
        public DateOnly? StartDate { get; set; }

        [Required(ErrorMessage = "Pick an end date.")]
        public DateOnly? EndDate { get; set; }

        public bool IsCurrent { get; set; }
    }

    public async Task OnGetAsync() => await LoadAsync();

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadAsync();
        if (Input.StartDate is not null && Input.EndDate is not null && Input.EndDate <= Input.StartDate)
            ModelState.AddModelError("Input.EndDate", "End date must be after the start date.");
        if (!ModelState.IsValid) return Page();

        if (Input.IsCurrent) await ClearCurrentAsync();
        var item = new Term { Name = Input.Name.Trim(), StartDate = Input.StartDate!.Value, EndDate = Input.EndDate!.Value, IsCurrent = Input.IsCurrent };
        db.Terms.Add(item);
        await db.SaveChangesAsync();
        await logger.LogAsync(User.Id(), "Create", "Term", item.Id, item.Name);
        TempData["toast"] = "Term added.";
        return LocalRedirect("/admin/terms");
    }

    public async Task<IActionResult> OnPostCurrentAsync(int id)
    {
        var item = await db.Terms.FirstOrDefaultAsync(t => t.Id == id);
        if (item is not null)
        {
            await ClearCurrentAsync();
            item.IsCurrent = true;
            await db.SaveChangesAsync();
            await logger.LogAsync(User.Id(), "SetCurrent", "Term", id, item.Name);
            TempData["toast"] = "Current term updated.";
        }
        return LocalRedirect("/admin/terms");
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var item = await db.Terms.FirstOrDefaultAsync(t => t.Id == id);
        if (item is null) return LocalRedirect("/admin/terms");
        if (await db.Subjects.AnyAsync(s => s.TermId == id))
        {
            TempData["toast_kind"] = "error";
            TempData["toast"] = "Delete the subjects of this term first.";
            return LocalRedirect("/admin/terms");
        }
        db.Terms.Remove(item);
        await db.SaveChangesAsync();
        await logger.LogAsync(User.Id(), "Delete", "Term", id, item.Name);
        TempData["toast"] = "Term deleted.";
        return LocalRedirect("/admin/terms");
    }

    private async Task ClearCurrentAsync()
    {
        foreach (var term in await db.Terms.Where(t => t.IsCurrent).ToListAsync()) term.IsCurrent = false;
    }

    private async Task LoadAsync() => Items = await db.Terms.AsNoTracking().OrderByDescending(t => t.StartDate).ToListAsync();
}
