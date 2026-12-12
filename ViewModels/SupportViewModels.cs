using System.ComponentModel.DataAnnotations;
using FinBridge.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FinBridge.ViewModels;

public class CreateTicketViewModel
{
    [Required, StringLength(100)] public string Subject { get; set; } = string.Empty;
    [Required, StringLength(40)] public string Category { get; set; } = string.Empty;
    [Display(Name = "Related application (optional)")] public int? BankingApplicationId { get; set; }
    [Required, StringLength(2000), Display(Name = "Describe your issue")]
    public string Description { get; set; } = string.Empty;
    [BindNever] public List<SelectListItem> Applications { get; set; } = new();
}

public class TicketDetailsViewModel
{
    public SupportTicket Ticket { get; set; } = null!;
    public IReadOnlyList<TicketMessage> Messages { get; set; } = Array.Empty<TicketMessage>();
    public bool IsAgent { get; set; }
}
