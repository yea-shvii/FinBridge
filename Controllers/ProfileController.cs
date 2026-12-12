using FinBridge.Data;
using FinBridge.Models;
using FinBridge.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FinBridge.Controllers;

[Authorize(Roles = "Customer")]
public class ProfileController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public ProfileController(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);

        if (userId == null)
            return Challenge();

        var profile = await _context.CustomerProfiles
            .FindAsync(userId);

        var model = new ProfileViewModel();

        if (profile != null)
        {
            model.FullName = profile.FullName;
            model.PhoneNumber = profile.PhoneNumber;
            model.City = profile.City;
            model.Address = profile.Address;
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(
        ProfileViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var userId = _userManager.GetUserId(User);

        if (userId == null)
            return Challenge();

        var profile = await _context.CustomerProfiles
            .FindAsync(userId);

        if (profile == null)
        {
            profile = new CustomerProfile
            {
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            };

            _context.CustomerProfiles.Add(profile);
        }

        profile.FullName = model.FullName.Trim();
        profile.PhoneNumber = model.PhoneNumber.Trim();
        profile.City = model.City.Trim();
        profile.Address = model.Address.Trim();
        profile.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Your profile has been saved successfully.";

        return RedirectToAction(nameof(Index));
    }
}