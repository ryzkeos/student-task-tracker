using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Data;
using StudentTaskTracker.Services;

namespace StudentTaskTracker.Pages;

public class LoginModel(AppDbContext db, PasswordService passwords, ActivityLogger logger, LoginThrottle throttle) : PageModel
{
    [BindProperty]
    public LoginInput Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public class LoginInput
    {
        [Required(ErrorMessage = "Enter your email.")]
        [EmailAddress(ErrorMessage = "Enter a valid email.")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Enter your password.")]
        public string Password { get; set; } = "";
    }

    public IActionResult OnGet() =>
        User.Identity?.IsAuthenticated == true ? LocalRedirect("/") : Page();

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();

        var email = Input.Email.Trim().ToLowerInvariant();
        if (throttle.IsLocked(email))
        {
            ModelState.AddModelError("Input.Password", "Too many tries. Wait 10 minutes and try again.");
            return Page();
        }

        var user = await db.Users.Include(u => u.Profile).FirstOrDefaultAsync(u => u.Email == email);
        if (user is null || !passwords.Verify(Input.Password, user.PasswordHash))
        {
            throttle.Fail(email);
            ModelState.AddModelError("Input.Password", "Email or password is incorrect. Check both and try again.");
            return Page();
        }

        if (!user.IsActive)
        {
            ModelState.AddModelError("Input.Email", "This account is turned off. Ask an admin to turn it on.");
            return Page();
        }

        throttle.Reset(email);
        user.LastLoginAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await logger.LogAsync(user.Id, "Login", "User", user.Id);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            UserClaims.Build(user),
            new AuthenticationProperties { IsPersistent = false });

        return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "/");
    }
}
