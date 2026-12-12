using FinBridge.Data;
using FinBridge.Models;
using FinBridge.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinBridge.Controllers;

[Authorize(Roles = "Customer")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public class ApplicationsController : Controller
{
    private const int MaxFileBytes = 2 * 1024 * 1024;
    private const int MaxRequestBytes = 8 * 1024 * 1024;
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public ApplicationsController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Challenge();
        var items = await _context.BankingApplications.AsNoTracking()
            .Where(a => a.CustomerId == userId)
            .Include(a => a.BankingProduct)
            .OrderByDescending(a => a.SubmittedAt).ThenByDescending(a => a.Id)
            .ToListAsync();
        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> Apply(int productId)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Challenge();
        var product = await _context.BankingProducts.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId && p.IsActive);
        if (product == null) return NotFound();
        await PrepareFormAsync(product, userId);
        return View(new ApplyViewModel { ProductId = product.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestBytes)]
    public async Task<IActionResult> Apply(ApplyViewModel model)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Challenge();
        var product = await _context.BankingProducts.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == model.ProductId && p.IsActive);
        if (product == null) return NotFound();
        if (!await PrepareFormAsync(product, userId))
            return View(model);

        if (product.RequiresIncomeProof && model.IncomeProof == null)
            ModelState.AddModelError(nameof(model.IncomeProof), "Income proof is required for this product.");
        if (!product.RequiresIncomeProof && model.IncomeProof != null)
            ModelState.AddModelError(nameof(model.IncomeProof), "Income proof is not required for this product.");
        if (!ModelState.IsValid) return View(model);

        var documents = new List<KycDocument>();
        var identity = await ReadDocumentAsync(model.IdentityProof!, nameof(model.IdentityProof), "Identity proof", "identity-proof");
        var address = await ReadDocumentAsync(model.AddressProof!, nameof(model.AddressProof), "Address proof", "address-proof");
        if (identity != null) documents.Add(identity);
        if (address != null) documents.Add(address);
        if (product.RequiresIncomeProof)
        {
            var income = await ReadDocumentAsync(model.IncomeProof!, nameof(model.IncomeProof), "Income proof", "income-proof");
            if (income != null) documents.Add(income);
        }
        if (!ModelState.IsValid) return View(model);

        var now = DateTime.UtcNow;
        var application = new BankingApplication
        {
            CustomerId = userId,
            BankingProductId = product.Id,
            Purpose = model.Purpose.Trim(),
            Status = ApplicationStatus.Submitted,
            SubmittedAt = now,
            UpdatedAt = now,
            Documents = documents,
            History = new List<ApplicationHistory>
            {
                new ApplicationHistory
                {
                    Status = ApplicationStatus.Submitted,
                    ChangedByUserId = userId,
                    ChangedAt = now,
                    Remarks = "Application and required documents submitted."
                }
            }
        };
        _context.BankingApplications.Add(application);
        // One SaveChanges call: EF Core persists this related graph atomically.
        await _context.SaveChangesAsync();
        TempData["Success"] = $"Application {application.Reference} submitted successfully.";
        return RedirectToAction(nameof(Details), new { id = application.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Challenge();
        var application = await _context.BankingApplications.AsNoTracking()
            .Include(a => a.BankingProduct)
            .FirstOrDefaultAsync(a => a.Id == id && a.CustomerId == userId);
        if (application == null) return NotFound();
        var documents = await _context.KycDocuments.AsNoTracking()
            .Where(d => d.BankingApplicationId == id)
            .OrderBy(d => d.Id)
            .Select(d => new KycDocumentItem(d.Id, d.DocumentType, d.FileName, d.SizeBytes))
            .ToListAsync();
        var history = await _context.ApplicationHistories.AsNoTracking()
            .Where(h => h.BankingApplicationId == id)
            .OrderBy(h => h.ChangedAt).ThenBy(h => h.Id).ToListAsync();
        return View(new ApplicationDetailsViewModel { Application = application, Documents = documents, History = history });
    }

    [HttpGet]
    public async Task<IActionResult> DownloadDocument(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Challenge();
        var document = await _context.KycDocuments.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id && d.Application.CustomerId == userId);
        if (document == null) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        // Serve as a download, never as inline active content.
        return File(document.Content, "application/octet-stream", document.FileName);
    }

    private async Task<bool> PrepareFormAsync(BankingProduct product, string userId)
    {
        ViewBag.Product = product;
        var hasProfile = await _context.CustomerProfiles.AsNoTracking().AnyAsync(p => p.UserId == userId);
        ViewBag.HasProfile = hasProfile;
        return hasProfile;
    }

    private async Task<KycDocument?> ReadDocumentAsync(IFormFile file, string field, string type, string safeName)
    {
        if (file.Length <= 0 || file.Length > MaxFileBytes)
        {
            ModelState.AddModelError(field, "Choose a non-empty file of at most 2 MB.");
            return null;
        }
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var mime = extension switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            _ => null
        };
        if (mime == null || !string.Equals(file.ContentType, mime, StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(field, "Only PDF, JPG and PNG files are accepted.");
            return null;
        }
        using var stream = new MemoryStream();
        await file.CopyToAsync(stream, HttpContext.RequestAborted);
        var bytes = stream.ToArray();
        if (bytes.Length == 0 || bytes.Length > MaxFileBytes || !HasSignature(bytes, extension))
        {
            ModelState.AddModelError(field, "The file content does not match its declared type or size.");
            return null;
        }
        return new KycDocument
        {
            DocumentType = type,
            FileName = safeName + extension,
            ContentType = mime,
            Content = bytes,
            SizeBytes = bytes.Length,
            UploadedAt = DateTime.UtcNow
        };
    }

    private static bool HasSignature(byte[] bytes, string extension) => extension switch
    {
        ".pdf" => bytes.AsSpan().StartsWith("%PDF-"u8),
        ".png" => bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
        ".jpg" or ".jpeg" => bytes.AsSpan().StartsWith(new byte[] { 255, 216, 255 }),
        _ => false
    };
}
