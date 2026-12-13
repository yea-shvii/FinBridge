using FinBridge.Data;
using FinBridge.Models;
using FinBridge.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinBridge.Controllers;

[Authorize(Roles = "Agent")]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public class AiAssistantController(ApplicationDbContext context, AiAssistantService assistant) : Controller
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(8192)]
    public async Task<IActionResult> Analyze(int id, bool syntheticConfirmed, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || !syntheticConfirmed)
            return BadRequest(new { error = "Confirm that the ticket contains fictional information only." });
        var ticket = await context.SupportTickets.AsNoTracking()
            .Include(t => t.BankingApplication).ThenInclude(a => a!.BankingProduct)
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (ticket == null) return NotFound(new { error = "Ticket not found." });
        if (ticket.Status != TicketStatus.Open)
            return Conflict(new { error = "This ticket is resolved. AI drafting is only available for open tickets." });
        var profile = await context.CustomerProfiles.AsNoTracking().Where(p => p.UserId == ticket.CustomerId)
            .Select(p => new { p.FullName, p.PhoneNumber, p.Address, p.City }).FirstOrDefaultAsync(cancellationToken);
        var email = await context.Users.AsNoTracking().Where(u => u.Id == ticket.CustomerId)
            .Select(u => u.Email).FirstOrDefaultAsync(cancellationToken);
        string?[] known = [email, profile?.FullName, profile?.PhoneNumber, profile?.Address, profile?.City];
        string Clean(string value, int max)
        {
            var redacted = AiAssistantService.Redact(value, known);
            return redacted.Length <= max ? redacted : redacted[..max] + " [truncated]";
        }
        var query = context.TicketMessages.AsNoTracking().Where(m => m.SupportTicketId == id);
        var first = await query.OrderBy(m => m.CreatedAt).ThenBy(m => m.Id).FirstOrDefaultAsync(cancellationToken);
        var recent = await query.OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id).Take(5).ToListAsync(cancellationToken);
        var count = await query.CountAsync(cancellationToken);
        var latestCustomer = await query.Where(m => !m.IsAgent).OrderByDescending(m => m.CreatedAt).ThenByDescending(m => m.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (first == null || latestCustomer == null) return BadRequest(new { error = "No customer message is available." });
        var messages = recent.Append(first).Append(latestCustomer).DistinctBy(m => m.Id).OrderBy(m => m.CreatedAt).ThenBy(m => m.Id).ToList();
        var input = new AiTicketContext(Clean(ticket.Subject, 100), ticket.Category,
            ticket.BankingApplication?.BankingProduct.Name, ticket.BankingApplication?.StatusLabel,
            count > messages.Count || messages.Any(m => m.Body.Length > 750),
            messages.Select(m => new AiMessage(m.IsAgent ? "agent" : "customer", Clean(m.Body, 750))).ToList());
        try
        {
            var result = await assistant.AnalyzeAsync(input, cancellationToken);
            // Do not present advice generated for an outdated conversation or application status.
            var current = await context.SupportTickets.AsNoTracking().Where(t => t.Id == id)
                .Select(t => new { t.Version, t.Status, AppStatus = t.BankingApplication == null ? (ApplicationStatus?)null : t.BankingApplication.Status })
                .FirstOrDefaultAsync(cancellationToken);
            if (current == null || current.Version != ticket.Version || current.Status != ticket.Status || current.AppStatus != ticket.BankingApplication?.Status)
                return Conflict(new { error = "The ticket or application status changed during analysis. Refresh before analyzing again." });
            return Json(result);
        }
        catch (AiAssistantException ex)
        { return StatusCode(ex.StatusCode, new { error = ex.Message }); }
    }
}
