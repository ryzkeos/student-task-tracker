using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;

namespace StudentTaskTracker.Pages;

public class ActivityModel(AppDbContext db) : PageModel
{
    public const int PageSize = 30;

    [Microsoft.AspNetCore.Mvc.BindProperty(SupportsGet = true)]
    public int PageNumber { get; set; } = 1;

    public List<ActivityLog> Items { get; private set; } = new();
    public int TotalCount { get; private set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));

    public async Task OnGetAsync()
    {
        TotalCount = await db.ActivityLogs.CountAsync();
        PageNumber = Math.Clamp(PageNumber, 1, TotalPages);
        Items = await db.ActivityLogs.AsNoTracking().Include(a => a.User)
            .OrderByDescending(a => a.CreatedAtUtc).ThenByDescending(a => a.Id)
            .Skip((PageNumber - 1) * PageSize).Take(PageSize).ToListAsync();
    }
}
