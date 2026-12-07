using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class RegisterModel(AppDbContext db, PasswordService passwords, ActivityLogger logger) : PageModel
{
    [BindProperty]
    public RegisterInput Input { get; set; } = new();

    public List<SelectListItem> Programs { get; set; } = new();
    public List<SelectListItem> Sections { get; set; } = new();
    public List<SelectListItem> Years { get; set; } = new();

    public class RegisterInput
    {
        [Required(ErrorMessage = "Enter your first name.")]
        [StringLength(60, ErrorMessage = "Use 60 characters or less.")]
        public string FirstName { get; set; } = "";

        [StringLength(60, ErrorMessage = "Use 60 characters or less.")]
        public string? MiddleName { get; set; }

        [Required(ErrorMessage = "Enter your last name.")]
        [StringLength(60, ErrorMessage = "Use 60 characters or less.")]
        public string LastName { get; set; } = "";

        [Required(ErrorMessage = "Enter your email.")]
        [EmailAddress(ErrorMessage = "Enter a valid email.")]
        [StringLength(254, ErrorMessage = "Use 254 characters or less.")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Enter your student number.")]
        [StringLength(30, ErrorMessage = "Use 30 characters or less.")]
        public string SchoolNumber { get; set; } = "";

        [StringLength(30, ErrorMessage = "Use 30 characters or less.")]
        public string? Phone { get; set; }

        public int? ProgramId { get; set; }
        public int? SectionId { get; set; }

        [Range(1, 6, ErrorMessage = "Pick a year from 1 to 6.")]
        public int? YearLevel { get; set; }

        [Required(ErrorMessage = "Enter a password.")]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Confirm your password.")]
        [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = "";
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (User.Identity?.IsAuthenticated == true) return LocalRedirect("/");
        await LoadOptionsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadOptionsAsync();

        var email = Input.Email.Trim().ToLowerInvariant();
        var passwordError = PasswordService.Validate(Input.Password);
        if (passwordError is not null) ModelState.AddModelError("Input.Password", passwordError);

        if (await db.Users.AnyAsync(u => u.Email == email))
            ModelState.AddModelError("Input.Email", "This email already has an account. Log in instead.");

        var number = Input.SchoolNumber.Trim();
        if (await db.Profiles.AnyAsync(p => p.SchoolNumber == number))
            ModelState.AddModelError("Input.SchoolNumber", "This student number is already registered.");

        if (Input.SectionId is not null && !await db.Sections.AnyAsync(s => s.Id == Input.SectionId))
            ModelState.AddModelError("Input.SectionId", "Pick a section from the list.");

        if (Input.ProgramId is not null && !await db.Programs.AnyAsync(p => p.Id == Input.ProgramId))
            ModelState.AddModelError("Input.ProgramId", "Pick a program from the list.");

        await CheckSectionAsync("Input");

        if (!ModelState.IsValid) return Page();

        var user = new AppUser
        {
            Email = email,
            PasswordHash = passwords.Hash(Input.Password),
            FirstName = Input.FirstName.Trim(),
            MiddleName = PageHelpers.Clean(Input.MiddleName),
            LastName = Input.LastName.Trim(),
            Role = UserRole.Student,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow,
            LastLoginAtUtc = DateTime.UtcNow,
            Profile = new UserProfile
            {
                SchoolNumber = number,
                Phone = PageHelpers.Clean(Input.Phone),
                ProgramId = Input.ProgramId,
                SectionId = Input.SectionId,
                YearLevel = Input.YearLevel
            }
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        await logger.LogAsync(user.Id, "Register", "User", user.Id);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, UserClaims.Build(user));
        TempData["toast"] = "Account created. Pick your subjects to start.";
        return LocalRedirect("/subjects");
    }

    private async Task CheckSectionAsync(string key)
    {
        if (Input.SectionId is null) return;
        var section = await db.Sections.AsNoTracking().FirstOrDefaultAsync(s => s.Id == Input.SectionId);
        if (section is null) return;
        if (Input.ProgramId is not null && Input.ProgramId != section.ProgramId)
            ModelState.AddModelError(key + ".SectionId", "This section belongs to a different program.");
        else if (Input.YearLevel is not null && Input.YearLevel != section.YearLevel)
            ModelState.AddModelError(key + ".SectionId", "This section belongs to a different year.");
    }

    private async Task LoadOptionsAsync()
    {
        Programs = await SelectOptions.ProgramsAsync(db);
        Sections = await SelectOptions.SectionsAsync(db);
        Years = SelectOptions.Years();
        Years.Insert(0, new SelectListItem("None", ""));
    }
}
