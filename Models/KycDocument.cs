using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinBridge.Models;

public class KycDocument
{
    public int Id { get; set; }
    public int BankingApplicationId { get; set; }
    [ForeignKey(nameof(BankingApplicationId))]
    public BankingApplication Application { get; set; } = null!;
    [Required, MaxLength(50)] public string DocumentType { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string FileName { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string ContentType { get; set; } = string.Empty;
    [Required] public byte[] Content { get; set; } = Array.Empty<byte>();
    public long SizeBytes { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
}
