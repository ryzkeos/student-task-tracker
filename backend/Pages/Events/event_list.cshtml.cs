using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class EventListModel(AppDbContext db, ActivityLogger logger) : PageModel
{
    public List<SchoolEvent> Upcoming { get; private set; } = new();
    public List<SchoolEvent> Past { get; private set; } = new();

    public async Task OnGetAsync()
    {
        var now = DateTime.UtcNow;
        var all = await db.Events.AsNoTracking().OrderBy(e => e.StartsAtUtc).Take(500).ToListAsync();
        Upcoming = all.Where(e => (e.EndsAtUtc ?? e.StartsAtUtc) >= now).ToList();
        Past = all.Where(e => (e.EndsAtUtc ?? e.StartsAtUtc) < now).OrderByDescending(e => e.StartsAtUtc).Take(20).ToList();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        if (!User.IsStaff()) return Forbid();
        var item = await db.Events.FirstOrDefaultAsync(e => e.Id == id);
        if (item is not null && !User.IsAdmin() && item.CreatedById != User.Id())
        {
            TempData["toast_kind"] = "error";
            TempData["toast"] = "You can only delete events you created.";
        }
        else if (item is not null)
        {
            db.Events.Remove(item);
            await db.SaveChangesAsync();
            await logger.LogAsync(User.Id(), "Delete", "Event", id, item.Title);
            TempData["toast"] = "Event deleted.";
        }
        return LocalRedirect("/events");
    }
}
