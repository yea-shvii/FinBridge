using FinBridge.Data;
using FinBridge.Models;
using FinBridge.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinBridge.Controllers;

[Authorize(Roles = "Admin")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public AdminController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(ApplicationStatus? status)
    {
        var query = _context.BankingApplications.AsNoTracking()
            .Include(a => a.BankingProduct).Include(a => a.Customer).AsQueryable();
        if (!ModelState.IsValid || (status.HasValue && !Enum.IsDefined(status.Value)))
            return BadRequest("Invalid application status.");
        if (status.HasValue) query = query.Where(a => a.Status == status.Value);
        ViewBag.StatusFilter = status;
        return View(await query.OrderByDescending(a => a.SubmittedAt).ThenByDescending(a => a.Id).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var application = await _context.BankingApplications.AsNoTracking()
            .Include(a => a.BankingProduct).Include(a => a.Customer)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (application == null) return NotFound();
        var profile = await _context.CustomerProfiles.AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == application.CustomerId);
        var documents = await _context.KycDocuments.AsNoTracking()
            .Where(d => d.BankingApplicationId == id).OrderBy(d => d.Id)
            .Select(d => new KycDocumentItem(d.Id, d.DocumentType, d.FileName, d.SizeBytes))
            .ToListAsync();
        var history = await _context.ApplicationHistories.AsNoTracking()
            .Where(h => h.BankingApplicationId == id).Include(h => h.ChangedByUser)
            .OrderBy(h => h.ChangedAt).ThenBy(h => h.Id).ToListAsync();
        return View(new AdminApplicationDetailsViewModel
        {
            Application = application, Profile = profile, Documents = documents, History = history
        });
    }

    [HttpGet]
    public async Task<IActionResult> DownloadDocument(int id)
    {
        var document = await _context.KycDocuments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (document == null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(document.Content, "application/octet-stream", document.FileName);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, string? decision, string? remarks, bool documentsReviewed)
    {
        var adminId = _userManager.GetUserId(User);
        if (adminId == null) return Challenge();
        var application = await _context.BankingApplications.Include(a => a.BankingProduct)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (application == null) return NotFound();
        IActionResult Error(string message)
        {
            TempData["Error"] = message;
            return RedirectToAction(nameof(Details), new { id });
        }
        if (!ModelState.IsValid) return Error("Invalid request.");
        var next = decision switch
        {
            "review" when application.Status == ApplicationStatus.Submitted => ApplicationStatus.UnderReview,
            "approve" when application.Status == ApplicationStatus.UnderReview => ApplicationStatus.Approved,
            "reject" when application.Status == ApplicationStatus.UnderReview => ApplicationStatus.Rejected,
            _ => (ApplicationStatus?)null
        };
        if (!next.HasValue) return Error("This status change is not permitted. Refresh and check the current status.");
        var note = remarks?.Trim() ?? string.Empty;
        if (note.Length > 500) return Error("Remarks must be at most 500 characters.");
        var final = next.Value == ApplicationStatus.Approved || next.Value == ApplicationStatus.Rejected;
        if (final && string.IsNullOrWhiteSpace(note)) return Error("Please enter a customer-facing decision reason.");
        if (next.Value == ApplicationStatus.Approved)
        {
            if (!documentsReviewed) return Error("Confirm that you reviewed the submitted documents before approving.");
            var types = await _context.KycDocuments.AsNoTracking().Where(d => d.BankingApplicationId == id)
                .Select(d => d.DocumentType).ToListAsync();
            if (!types.Contains("Identity proof") || !types.Contains("Address proof") ||
                (application.BankingProduct.RequiresIncomeProof && !types.Contains("Income proof")))
                return Error("Required documents are missing. Approval is not permitted.");
        }
        if (!final && string.IsNullOrWhiteSpace(note)) note = "Application review has started.";
        var now = DateTime.UtcNow;
        application.Status = next.Value;
        application.UpdatedAt = now;
        _context.ApplicationHistories.Add(new ApplicationHistory
        {
            BankingApplicationId = application.Id, ChangedByUserId = adminId,
            Status = next.Value, Remarks = note, ChangedAt = now
        });
        if (final)
        {
            _context.Notifications.Add(new Notification
            {
                UserId = application.CustomerId, BankingApplicationId = application.Id,
                Decision = next.Value, Title = $"Application {application.StatusLabel.ToLowerInvariant()}",
                Message = $"Your {application.BankingProduct.Name} application ({application.Reference}) has been {application.StatusLabel.ToLowerInvariant()}. {note}",
                CreatedAt = now
            });
        }
        // Single relational SaveChanges transaction: decision, history and notification succeed together.
        // Status is an EF concurrency token (configured in ApplicationDbContext).
        try { await _context.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException)
        {
            return Error("Another reviewer changed this application. Please review its latest status.");
        }
        TempData["Success"] = final ? "Decision saved and customer notified." : "Application is now under review.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
