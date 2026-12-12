using System.ComponentModel.DataAnnotations;

namespace FinBridge.Models;

public class BankingProduct
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Category { get; set; } = string.Empty;

    public bool RequiresIncomeProof { get; set; }

    public bool IsActive { get; set; } = true;
}