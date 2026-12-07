using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

[Authorize(Roles = "Admin,Teacher")]
public class EventEditModel(AppDbContext db, AppClock clock, ActivityLogger logger) : PageModel
{
    [BindProperty]
    public EventInput Input { get; set; } = new();

    public int? EventId { get; private set; }

    public class EventInput
    {
        [Required(ErrorMessage = "Enter a title.")]
        [StringLength(160, ErrorMessage = "Use 160 characters or less.")]
        public string Title { get; set; } = "";

        [StringLength(1000, ErrorMessage = "Use 1000 characters or less.")]
        public string? Description { get; set; }

        [StringLength(120, ErrorMessage = "Use 120 characters or less.")]
        public string? Location { get; set; }

        [Required(ErrorMessage = "Pick a start date and time.")]
        public DateTime? StartLocal { get; set; }

        public DateTime? EndLocal { get; set; }
    }

    private bool CanManage(SchoolEvent item) => User.IsAdmin() || item.CreatedById == User.Id();

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is null)
        {
            Input.StartLocal = clock.TodayLocal.AddDays(1).AddHours(9);
            return Page();
        }
        var item = await db.Events.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (item is null) return NotFound();
        if (!CanManage(item)) return Forbid();
        EventId = item.Id;
        Input = new EventInput
        {
            Title = item.Title,
            Description = item.Description,
            Location = item.Location,
            StartLocal = clock.ToLocal(item.StartsAtUtc),
            EndLocal = item.EndsAtUtc is null ? null : clock.ToLocal(item.EndsAtUtc.Value)
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        SchoolEvent? item = null;
        if (id is not null)
        {
            item = await db.Events.FirstOrDefaultAsync(e => e.Id == id);
            if (item is null) return NotFound();
            if (!CanManage(item)) return Forbid();
            EventId = item.Id;
        }

        if (Input.EndLocal is not null && Input.StartLocal is not null && Input.EndLocal <= Input.StartLocal)
            ModelState.AddModelError("Input.EndLocal", "End must be after the start.");
        if (!ModelState.IsValid) return Page();

        if (item is null)
        {
            item = new SchoolEvent { CreatedById = User.Id() };
            db.Events.Add(item);
        }
        item.Title = Input.Title.Trim();
        item.Description = PageHelpers.Clean(Input.Description);
        item.Location = PageHelpers.Clean(Input.Location);
        item.StartsAtUtc = clock.ToUtc(Input.StartLocal!.Value);
        item.EndsAtUtc = Input.EndLocal is null ? null : clock.ToUtc(Input.EndLocal.Value);
        await db.SaveChangesAsync();
        await logger.LogAsync(User.Id(), id is null ? "Create" : "Update", "Event", item.Id, item.Title);

        TempData["toast"] = id is null ? "Event added." : "Event saved.";
        return LocalRedirect("/events");
    }
}
