using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace FinBridge.Models;

public enum TicketStatus { Open, Resolved }

public class SupportTicket
{
    public int Id { get; set; }
    [Required] public string CustomerId { get; set; } = string.Empty;
    public IdentityUser Customer { get; set; } = null!;
    public int? BankingApplicationId { get; set; }
    public BankingApplication? BankingApplication { get; set; }
    [Required, MaxLength(100)] public string Subject { get; set; } = string.Empty;
    [Required, MaxLength(40)] public string Category { get; set; } = string.Empty;
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
    public string? ResolvedByUserId { get; set; }
    public int Version { get; set; }
    public ICollection<TicketMessage> Messages { get; set; } = new List<TicketMessage>();
    public string Reference => $"TKT-{Id:D6}";
}

public static class SupportCategories
{
    public static IReadOnlyList<string> All { get; } = Array.AsReadOnly(new[]
    {
        "Application status", "KYC documents", "Product enquiry", "Account access", "Technical issue", "Other"
    });
}
