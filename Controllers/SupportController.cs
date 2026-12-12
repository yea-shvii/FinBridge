using FinBridge.Data;
using FinBridge.Models;
using FinBridge.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FinBridge.Controllers;

[Authorize(Roles = "Customer,Agent")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public class SupportController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<IdentityUser> _userManager;
    public SupportController(ApplicationDbContext context, UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Agents use a shared queue; customers can see only their own tickets.
    private IQueryable<SupportTicket> AccessibleTickets(string userId) =>
        User.IsInRole("Agent") ? _context.SupportTickets :
            _context.SupportTickets.Where(t => t.CustomerId == userId);

    [HttpGet]
    public async Task<IActionResult> Index(TicketStatus? status, int pageNumber = 1)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Challenge();
        if (!ModelState.IsValid || (status.HasValue && !Enum.IsDefined(status.Value)) || pageNumber < 1 || pageNumber > 100000)
            return BadRequest("Invalid ticket filter.");
        var query = AccessibleTickets(userId).AsNoTracking();
        if (status.HasValue) query = query.Where(t => t.Status == status.Value);
        const int pageSize = 25;
        var count = await query.CountAsync();
        ViewBag.StatusFilter = status?.ToString();
        ViewBag.Page = pageNumber;
        ViewBag.HasNext = (long)pageNumber * pageSize < count;
        ViewBag.Total = count;
        return View(await query.OrderByDescending(t => t.UpdatedAt).ThenByDescending(t => t.Id)
            .Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync());
    }

    [HttpGet]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Create(int? applicationId)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Challenge();
        if (!ModelState.IsValid) return BadRequest();
        if (applicationId.HasValue && !await OwnsApplication(userId, applicationId.Value)) return NotFound();
        var model = new CreateTicketViewModel { BankingApplicationId = applicationId };
        await PopulateApplications(model, userId);
        return View(model);
    }

    [HttpPost]
    [Authorize(Roles = "Customer")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(32768)]
    public async Task<IActionResult> Create(CreateTicketViewModel model)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Challenge();
        if (!SupportCategories.All.Contains(model.Category))
            ModelState.AddModelError(nameof(model.Category), "Select a supported issue category.");
        if (model.BankingApplicationId.HasValue && !await OwnsApplication(userId, model.BankingApplicationId.Value))
            ModelState.AddModelError(nameof(model.BankingApplicationId), "Select one of your own applications.");
        if (!ModelState.IsValid)
        {
            await PopulateApplications(model, userId);
            return View(model);
        }
        var now = DateTime.UtcNow;
        var ticket = new SupportTicket
        {
            CustomerId = userId, BankingApplicationId = model.BankingApplicationId,
            Subject = model.Subject.Trim(), Category = model.Category,
            Status = TicketStatus.Open, CreatedAt = now, UpdatedAt = now,
            Messages = new List<TicketMessage>
            {
                new TicketMessage { SenderId = userId, IsAgent = false, Body = model.Description.Trim(), CreatedAt = now }
            }
        };
        _context.SupportTickets.Add(ticket);
        // Ticket and first message are inserted atomically by EF Core.
        await _context.SaveChangesAsync();
        TempData["Success"] = "Your support ticket has been created.";
        return RedirectToAction(nameof(Details), new { id = ticket.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Challenge();
        var ticket = await AccessibleTickets(userId).AsNoTracking()
            .Include(t => t.BankingApplication).ThenInclude(a => a!.BankingProduct)
            .FirstOrDefaultAsync(t => t.Id == id);
        if (ticket == null) return NotFound();
        var messages = await _context.TicketMessages.AsNoTracking()
            .Where(m => m.SupportTicketId == id).OrderBy(m => m.CreatedAt).ThenBy(m => m.Id).ToListAsync();
        return View(new TicketDetailsViewModel { Ticket = ticket, Messages = messages, IsAgent = User.IsInRole("Agent") });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(32768)]
    public async Task<IActionResult> Reply(int id, string? body)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Challenge();
        var ticket = await AccessibleTickets(userId).FirstOrDefaultAsync(t => t.Id == id);
        if (ticket == null) return NotFound();
        if (ticket.Status != TicketStatus.Open) return TicketError(id, "This ticket is resolved. Create a new ticket if you need further assistance.");
        var text = body?.Trim() ?? string.Empty;
        if (!ModelState.IsValid || text.Length == 0 || text.Length > 2000)
            return TicketError(id, "Enter a message between 1 and 2000 characters.");
        var now = DateTime.UtcNow;
        _context.TicketMessages.Add(new TicketMessage
        {
            SupportTicketId = ticket.Id, SenderId = userId,
            IsAgent = User.IsInRole("Agent"), Body = text, CreatedAt = now
        });
        ticket.UpdatedAt = now;
        ticket.Version++;
        try { await _context.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return TicketError(id, "The ticket changed while you were replying. Refresh and send your reply again if needed."); }
        TempData["Success"] = "Message sent.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [Authorize(Roles = "Agent")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Resolve(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (userId == null) return Challenge();
        if (!ModelState.IsValid) return BadRequest();
        var ticket = await AccessibleTickets(userId).FirstOrDefaultAsync(t => t.Id == id);
        if (ticket == null) return NotFound();
        if (ticket.Status != TicketStatus.Open) return TicketError(id, "This ticket has already been resolved.");
        if (!await _context.TicketMessages.AnyAsync(m => m.SupportTicketId == id && m.IsAgent))
            return TicketError(id, "Send a response to the customer before resolving the ticket.");
        var now = DateTime.UtcNow;
        ticket.Status = TicketStatus.Resolved;
        ticket.ResolvedAt = now;
        ticket.ResolvedByUserId = userId;
        ticket.UpdatedAt = now;
        ticket.Version++;
        try { await _context.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return TicketError(id, "The ticket changed. Review its latest conversation before resolving."); }
        TempData["Success"] = "Ticket resolved.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private Task<bool> OwnsApplication(string userId, int id) =>
        _context.BankingApplications.AnyAsync(a => a.Id == id && a.CustomerId == userId);

    private async Task PopulateApplications(CreateTicketViewModel model, string userId)
    {
        var records = await _context.BankingApplications.AsNoTracking().Where(a => a.CustomerId == userId)
            .OrderByDescending(a => a.Id).Select(a => new { a.Id, a.BankingProduct.Name }).ToListAsync();
        model.Applications = records.Select(a => new SelectListItem($"FB-{a.Id:D6} · {a.Name}", a.Id.ToString())).ToList();
    }

    private IActionResult TicketError(int id, string message)
    {
        TempData["Error"] = message;
        return RedirectToAction(nameof(Details), new { id });
    }
}
