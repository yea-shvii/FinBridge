using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace FinBridge.Models;

public class ApplicationHistory
{
    public int Id { get; set; }
    public int BankingApplicationId { get; set; }
    [ForeignKey(nameof(BankingApplicationId))]
    public BankingApplication Application { get; set; } = null!;
    public ApplicationStatus Status { get; set; }
    [Required] public string ChangedByUserId { get; set; } = string.Empty;
    [ForeignKey(nameof(ChangedByUserId))]
    public IdentityUser ChangedByUser { get; set; } = null!;
    [MaxLength(500)] public string Remarks { get; set; } = string.Empty;
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
    public string StatusLabel => Status == ApplicationStatus.UnderReview ? "Under review" : Status.ToString();
}
