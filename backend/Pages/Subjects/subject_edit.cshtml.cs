using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

[Authorize(Roles = "Admin")]
public class SubjectEditModel(AppDbContext db, ActivityLogger logger) : PageModel
{
    [BindProperty]
    public SubjectInput Input { get; set; } = new();

    [BindProperty]
    public MeetingInput Meeting { get; set; } = new();

    [BindProperty]
    public LoadInput Load { get; set; } = new();

    public List<TeachingLoad> Loads { get; private set; } = new();
    public List<SelectListItem> LoadTeacherOptions { get; private set; } = new();
    public List<SelectListItem> LoadSectionOptions { get; private set; } = new();

    public int? SubjectId { get; private set; }
    public List<ClassMeeting> Meetings { get; private set; } = new();
    public List<SelectListItem> TermOptions { get; private set; } = new();
    public List<SelectListItem> TeacherOptions { get; private set; } = new();
    public List<SelectListItem> ProgramOptions { get; private set; } = new();
    public List<SelectListItem> YearOptions { get; private set; } = new();
    public List<SelectListItem> ColorOptions { get; } = SelectOptions.Colors();
    public List<SelectListItem> DayOptions { get; } = SelectOptions.Days();
    public List<SelectListItem> SectionOptions { get; private set; } = new();

    public class SubjectInput
    {
        public int? TermId { get; set; }

        [Required(ErrorMessage = "Enter a subject code.")]
        [StringLength(20, ErrorMessage = "Use 20 characters or less.")]
        public string Code { get; set; } = "";

        [Required(ErrorMessage = "Enter a subject name.")]
        [StringLength(120, ErrorMessage = "Use 120 characters or less.")]
        public string Name { get; set; } = "";

        [Range(1, 12, ErrorMessage = "Enter units from 1 to 12.")]
        public int Units { get; set; } = 3;

        public string Color { get; set; } = "#4f8cff";

        [StringLength(500, ErrorMessage = "Use 500 characters or less.")]
        public string? Description { get; set; }

        public int? TeacherId { get; set; }
        public int? ProgramId { get; set; }
        public int? YearLevel { get; set; }
    }

    public class LoadInput
    {
        public int? TeacherId { get; set; }
        public int? SectionId { get; set; }
    }

    public class MeetingInput
    {
        public DayOfWeek? Day { get; set; }
        public TimeOnly? StartTime { get; set; }
        public TimeOnly? EndTime { get; set; }
        public string? Room { get; set; }
        public int? SectionId { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is not null)
        {
            var subject = await db.Subjects.AsNoTracking().Include(s => s.Meetings).ThenInclude(m => m.Section).ThenInclude(s => s!.Program).FirstOrDefaultAsync(s => s.Id == id);
            if (subject is null) return NotFound();
            SubjectId = subject.Id;
            Meetings = subject.Meetings.OrderBy(m => m.Day).ThenBy(m => m.StartTime).ToList();
            Input = new SubjectInput
            {
                TermId = subject.TermId,
                Code = subject.Code,
                Name = subject.Name,
                Units = subject.Units,
                Color = subject.Color,
                Description = subject.Description,
                TeacherId = subject.TeacherId,
                ProgramId = subject.ProgramId,
                YearLevel = subject.YearLevel
            };
        }
        await LoadOptionsAsync();
        if (id is null) Input.TermId = int.TryParse(TermOptions.FirstOrDefault()?.Value, out var first) ? first : null;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        Subject? subject = null;
        if (id is not null)
        {
            subject = await db.Subjects.Include(s => s.Meetings).ThenInclude(m => m.Section).ThenInclude(s => s!.Program).FirstOrDefaultAsync(s => s.Id == id);
            if (subject is null) return NotFound();
            SubjectId = subject.Id;
            Meetings = subject.Meetings.OrderBy(m => m.Day).ThenBy(m => m.StartTime).ToList();
        }
        await LoadOptionsAsync();
        ModelState.Remove("Meeting.Day");

        var code = Input.Code.Trim().ToUpperInvariant();
        if (Input.TermId is null || TermOptions.All(o => o.Value != Input.TermId.ToString()))
            ModelState.AddModelError("Input.TermId", "Pick a term from the list.");
        else if (await db.Subjects.AnyAsync(s => s.TermId == Input.TermId && s.Code == code && s.Id != id))
            ModelState.AddModelError("Input.Code", "This code is already used in this term.");
        if (ColorOptions.All(o => o.Value != Input.Color))
            ModelState.AddModelError("Input.Color", "Pick a color from the list.");
        if (Input.TeacherId is not null && TeacherOptions.All(o => o.Value != Input.TeacherId.ToString()))
            ModelState.AddModelError("Input.TeacherId", "Pick a teacher from the list.");
        if (Input.ProgramId is not null && ProgramOptions.All(o => o.Value != Input.ProgramId.ToString()))
            ModelState.AddModelError("Input.ProgramId", "Pick a program from the list.");
        if (Input.YearLevel is not null && YearOptions.All(o => o.Value != Input.YearLevel.ToString()))
            ModelState.AddModelError("Input.YearLevel", "Pick a year from the list.");

        if (!ModelState.IsValid) return Page();

        if (subject is null)
        {
            subject = new Subject();
            db.Subjects.Add(subject);
        }
        subject.TermId = Input.TermId!.Value;
        subject.Code = code;
        subject.Name = Input.Name.Trim();
        subject.Units = Input.Units;
        subject.Color = Input.Color;
        subject.Description = PageHelpers.Clean(Input.Description);
        subject.TeacherId = Input.TeacherId;
        subject.ProgramId = Input.ProgramId;
        subject.YearLevel = Input.YearLevel;
        await db.SaveChangesAsync();
        await logger.LogAsync(User.Id(), id is null ? "Create" : "Update", "Subject", subject.Id, subject.Code);

        TempData["toast"] = id is null ? "Subject added. Add its meetings next." : "Subject saved.";
        return LocalRedirect(id is null ? $"/subjects/edit/{subject.Id}" : "/subjects");
    }

    public async Task<IActionResult> OnPostAddMeetingAsync(int id)
    {
        var subject = await db.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
        if (subject is null) return NotFound();

        string? error = null;
        if (Meeting.Day is null || Meeting.StartTime is null || Meeting.EndTime is null) error = "Pick the day, start time and end time.";
        else if (Meeting.EndTime <= Meeting.StartTime) error = "End time must be after the start time.";
        else if (Meeting.Room is { Length: > 40 }) error = "Use 40 characters or less for the room.";
        else if (Meeting.SectionId is not null && !await db.Sections.AnyAsync(s => s.Id == Meeting.SectionId)) error = "Pick a section from the list.";

        if (error is not null)
        {
            TempData["toast_kind"] = "error";
            TempData["toast"] = error;
        }
        else
        {
            db.Meetings.Add(new ClassMeeting
            {
                SubjectId = id,
                Day = Meeting.Day!.Value,
                StartTime = Meeting.StartTime!.Value,
                EndTime = Meeting.EndTime!.Value,
                Room = PageHelpers.Clean(Meeting.Room),
                SectionId = Meeting.SectionId
            });
            await db.SaveChangesAsync();
            TempData["toast"] = "Meeting added.";
        }
        return LocalRedirect($"/subjects/edit/{id}");
    }

    public async Task<IActionResult> OnPostRemoveMeetingAsync(int id, int meetingId)
    {
        var meeting = await db.Meetings.FirstOrDefaultAsync(m => m.Id == meetingId && m.SubjectId == id);
        if (meeting is not null)
        {
            db.Meetings.Remove(meeting);
            await db.SaveChangesAsync();
            TempData["toast"] = "Meeting removed.";
        }
        return LocalRedirect($"/subjects/edit/{id}");
    }

    public async Task<IActionResult> OnPostAddLoadAsync(int id)
    {
        var subject = await db.Subjects.FirstOrDefaultAsync(s => s.Id == id);
        if (subject is null) return NotFound();
        SubjectId = id;
        await LoadOptionsAsync();

        string? error = null;
        if (Load.TeacherId is null || LoadTeacherOptions.All(o => o.Value != Load.TeacherId.ToString())) error = "Pick a teacher from the list.";
        else if (Load.SectionId is null || LoadSectionOptions.All(o => o.Value != Load.SectionId.ToString())) error = "Pick a section that this subject is open to.";
        else if (await db.TeachingLoads.AnyAsync(l => l.TeacherId == Load.TeacherId && l.SubjectId == id && l.SectionId == Load.SectionId)) error = "This teacher already teaches this section.";

        if (error is not null)
        {
            TempData["toast_kind"] = "error";
            TempData["toast"] = error;
        }
        else
        {
            db.TeachingLoads.Add(new TeachingLoad { TeacherId = Load.TeacherId!.Value, SubjectId = id, SectionId = Load.SectionId!.Value });
            subject.TeacherId ??= Load.TeacherId;
            await db.SaveChangesAsync();
            await logger.LogAsync(User.Id(), "AssignLoad", "Subject", id, $"{subject.Code} teacher {Load.TeacherId} section {Load.SectionId}");
            TempData["toast"] = "Teaching load added.";
        }
        return LocalRedirect($"/subjects/edit/{id}");
    }

    public async Task<IActionResult> OnPostRemoveLoadAsync(int id, int loadId)
    {
        var load = await db.TeachingLoads.FirstOrDefaultAsync(l => l.Id == loadId && l.SubjectId == id);
        if (load is not null)
        {
            db.TeachingLoads.Remove(load);
            await db.SaveChangesAsync();
            await logger.LogAsync(User.Id(), "RemoveLoad", "Subject", id, $"teacher {load.TeacherId} section {load.SectionId}");
            TempData["toast"] = "Teaching load removed.";
        }
        return LocalRedirect($"/subjects/edit/{id}");
    }

    private async Task LoadOptionsAsync()
    {
        TermOptions = await SelectOptions.TermsAsync(db);
        var teachers = await db.Users.AsNoTracking().Where(u => u.Role == UserRole.Teacher && u.IsActive)
            .OrderBy(u => u.LastName).ThenBy(u => u.FirstName).ToListAsync();
        TeacherOptions = new() { new SelectListItem("Not Assigned", "") };
        TeacherOptions.AddRange(teachers.Select(t => new SelectListItem($"{t.LastName}, {t.FirstName}", t.Id.ToString())));
        ProgramOptions = await SelectOptions.ProgramsAsync(db, false);
        ProgramOptions.Insert(0, new SelectListItem("Any Program", ""));
        SectionOptions = await SelectOptions.SectionsAsync(db, false);
        SectionOptions.Insert(0, new SelectListItem("All Sections", ""));
        YearOptions = SelectOptions.Years();
        YearOptions.Insert(0, new SelectListItem("Any Year", ""));

        LoadTeacherOptions = new() { new SelectListItem("Select Teacher", "") };
        LoadTeacherOptions.AddRange(teachers.Select(t => new SelectListItem($"{t.LastName}, {t.FirstName}", t.Id.ToString())));
        LoadSectionOptions = new() { new SelectListItem("Select Section", "") };
        if (SubjectId is int subjectId)
        {
            var subject = await db.Subjects.AsNoTracking().FirstOrDefaultAsync(s => s.Id == subjectId);
            var sections = await db.Sections.AsNoTracking().Include(s => s.Program)
                .Where(s => (subject!.ProgramId == null || s.ProgramId == subject.ProgramId) && (subject.YearLevel == null || s.YearLevel == subject.YearLevel))
                .OrderBy(s => s.Program!.Code).ThenBy(s => s.YearLevel).ThenBy(s => s.Name).ToListAsync();
            LoadSectionOptions.AddRange(sections.Select(s => new SelectListItem(PageHelpers.SectionLabel(s), s.Id.ToString())));
            Loads = await db.TeachingLoads.AsNoTracking().Include(l => l.Teacher).Include(l => l.Section).ThenInclude(s => s!.Program)
                .Where(l => l.SubjectId == subjectId)
                .OrderBy(l => l.Section!.YearLevel).ThenBy(l => l.Section!.Name).ToListAsync();
        }
    }
}
