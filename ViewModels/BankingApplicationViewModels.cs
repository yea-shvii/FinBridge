using System.ComponentModel.DataAnnotations;
using FinBridge.Models;
using Microsoft.AspNetCore.Http;

namespace FinBridge.ViewModels;

public class ApplyViewModel
{
    [Range(1, int.MaxValue)] public int ProductId { get; set; }
    [Required(ErrorMessage = "Please enter the purpose of your application.")]
    [StringLength(500)]
    public string Purpose { get; set; } = string.Empty;
    [Required(ErrorMessage = "Upload an identity proof.")]
    [Display(Name = "Identity proof")]
    public IFormFile? IdentityProof { get; set; }
    [Required(ErrorMessage = "Upload an address proof.")]
    [Display(Name = "Address proof")]
    public IFormFile? AddressProof { get; set; }
    [Display(Name = "Income proof")]
    public IFormFile? IncomeProof { get; set; }
}

public record KycDocumentItem(int Id, string DocumentType, string FileName, long SizeBytes);

public class ApplicationDetailsViewModel
{
    public BankingApplication Application { get; set; } = null!;
    public List<KycDocumentItem> Documents { get; set; } = new();
    public List<ApplicationHistory> History { get; set; } = new();
}
