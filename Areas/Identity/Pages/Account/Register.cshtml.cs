using System.ComponentModel.DataAnnotations;
using FinBridge.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace FinBridge.Areas.Identity.Pages.Account;

[AllowAnonymous]
public class RegisterModel : PageModel
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly ApplicationDbContext _context;

    public RegisterModel(
        UserManager<IdentityUser> userManager,
        SignInManager<IdentityUser> signInManager,
        ApplicationDbContext context)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public class InputModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 8)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare(nameof(Password))]
        public string ConfirmPassword { get; set; }
            = string.Empty;
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        var user = new IdentityUser
        {
            UserName = Input.Email,
            Email = Input.Email
        };

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var result = await _userManager.CreateAsync(
            user, Input.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(
                    string.Empty, error.Description);

            return Page();
        }

        var roleResult = await _userManager.AddToRoleAsync(
            user, "Customer");

        if (!roleResult.Succeeded)
        {
            ModelState.AddModelError(
                string.Empty,
                "Registration could not be completed.");

            return Page();
        }

        await transaction.CommitAsync();

        if (_userManager.Options.SignIn.RequireConfirmedAccount)
        {
            return RedirectToPage("./Login");
        }

        await _signInManager.SignInAsync(
            user, isPersistent: false);

        return LocalRedirect(Url.Content("~/Home/Dashboard"));
    }
}