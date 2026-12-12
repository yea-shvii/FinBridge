using FinBridge.Models;

namespace FinBridge.ViewModels;

public class AdminApplicationDetailsViewModel
{
    public BankingApplication Application { get; set; } = null!;
    public CustomerProfile? Profile { get; set; }
    public List<KycDocumentItem> Documents { get; set; } = new();
    public List<ApplicationHistory> History { get; set; } = new();
}
