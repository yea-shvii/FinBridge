using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace FinBridge.Models;

public enum ApplicationStatus
{
    Submitted = 0,
    UnderReview = 1,
    Approved = 2,
    Rejected = 3
}

public class BankingApplication
{
    public int Id { get; set; }
    [Required] public string CustomerId { get; set; } = string.Empty;
    public IdentityUser Customer { get; set; } = null!;
    public int BankingProductId { get; set; }
    public BankingProduct BankingProduct { get; set; } = null!;
    [Required, MaxLength(500)] public string Purpose { get; set; } = string.Empty;
    public ApplicationStatus Status { get; set; } = ApplicationStatus.Submitted;
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<KycDocument> Documents { get; set; } = new List<KycDocument>();
    public ICollection<ApplicationHistory> History { get; set; } = new List<ApplicationHistory>();

    public string Reference => $"FB-{Id:D6}";
    public string StatusLabel => Status == ApplicationStatus.UnderReview ? "Under review" : Status.ToString();
}
