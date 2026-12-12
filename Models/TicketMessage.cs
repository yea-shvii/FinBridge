using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace FinBridge.Models;

public class TicketMessage
{
    public int Id { get; set; }
    public int SupportTicketId { get; set; }
    public SupportTicket SupportTicket { get; set; } = null!;
    [Required] public string SenderId { get; set; } = string.Empty;
    public IdentityUser Sender { get; set; } = null!;
    public bool IsAgent { get; set; }
    [Required, MaxLength(2000)] public string Body { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
