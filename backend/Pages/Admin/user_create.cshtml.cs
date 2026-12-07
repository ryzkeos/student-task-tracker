using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Domain;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class UserCreateModel(AppDbContext db, PasswordService passwords, ActivityLogger logger) : PageModel
{
    [BindProperty]
    public CreateInput Input { get; set; } = new();

    public List<SelectListItem> RoleOptions { get; } = SelectOptions.FromEnum<UserRole>();

    public class CreateInput
    {
        [Required(ErrorMessage = "Enter a first name.")]
        [StringLength(60, ErrorMessage = "Use 60 characters or less.")]
        public string FirstName { get; set; } = "";

        [Required(ErrorMessage = "Enter a last name.")]
        [StringLength(60, ErrorMessage = "Use 60 characters or less.")]
        public string LastName { get; set; } = "";

        [Required(ErrorMessage = "Enter an email.")]
        [EmailAddress(ErrorMessage = "Enter a valid email.")]
        [StringLength(254, ErrorMessage = "Use 254 characters or less.")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Enter a school number.")]
        [StringLength(30, ErrorMessage = "Use 30 characters or less.")]
        public string SchoolNumber { get; set; } = "";

        public UserRole Role { get; set; } = UserRole.Teacher;

        [Required(ErrorMessage = "Enter a password.")]
        public string Password { get; set; } = "";
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var email = Input.Email.Trim().ToLowerInvariant();
        var number = Input.SchoolNumber.Trim();
        var rule = PasswordService.Validate(Input.Password);
        if (rule is not null) ModelState.AddModelError("Input.Password", rule);
        if (await db.Users.AnyAsync(u => u.Email == email)) ModelState.AddModelError("Input.Email", "This email already has an account.");
        if (await db.Profiles.AnyAsync(p => p.SchoolNumber == number)) ModelState.AddModelError("Input.SchoolNumber", "This number is already registered.");
        if (!Enum.IsDefined(Input.Role)) ModelState.AddModelError("Input.Role", "Pick a valid role.");
        if (!ModelState.IsValid) return Page();

        var user = new AppUser
        {
            Email = email,
            FirstName = Input.FirstName.Trim(),
            LastName = Input.LastName.Trim(),
            Role = Input.Role,
            PasswordHash = passwords.Hash(Input.Password),
            CreatedAtUtc = DateTime.UtcNow,
            Profile = new UserProfile { SchoolNumber = number }
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        await logger.LogAsync(User.Id(), "Create", "User", user.Id, $"{user.Email} as {user.Role}");

        TempData["toast"] = "User added.";
        return LocalRedirect("/admin/users");
    }
}
