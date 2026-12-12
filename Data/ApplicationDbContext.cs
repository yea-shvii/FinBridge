using FinBridge.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FinBridge.Data;

public class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }
    public DbSet<CustomerProfile> CustomerProfiles => Set<CustomerProfile>();
    public DbSet<BankingProduct> BankingProducts => Set<BankingProduct>();
    public DbSet<BankingApplication> BankingApplications => Set<BankingApplication>();
    public DbSet<KycDocument> KycDocuments => Set<KycDocument>();
    public DbSet<ApplicationHistory> ApplicationHistories => Set<ApplicationHistory>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<TicketMessage> TicketMessages => Set<TicketMessage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        // Prevent competing admin requests from overwriting an application decision.
        builder.Entity<BankingApplication>().Property(a => a.Status).IsConcurrencyToken();
        builder.Entity<Notification>().HasIndex(n => n.BankingApplicationId).IsUnique();
        builder.Entity<Notification>().HasIndex(n => new { n.UserId, n.CreatedAt });
        builder.Entity<SupportTicket>().Property(t => t.Version).IsConcurrencyToken();
        builder.Entity<SupportTicket>().HasIndex(t => new { t.CustomerId, t.UpdatedAt });
        builder.Entity<SupportTicket>().HasIndex(t => new { t.Status, t.UpdatedAt });
        builder.Entity<SupportTicket>().HasOne(t => t.Customer).WithMany()
            .HasForeignKey(t => t.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<SupportTicket>().HasOne(t => t.BankingApplication).WithMany()
            .HasForeignKey(t => t.BankingApplicationId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<TicketMessage>().HasOne(m => m.Sender).WithMany()
            .HasForeignKey(m => m.SenderId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<TicketMessage>().HasIndex(m => new { m.SupportTicketId, m.CreatedAt });
        builder.Entity<BankingProduct>().HasData(
            new BankingProduct
            {
                Id = 1, Name = "Savings Account", Category = "Accounts",
                Description = "A convenient account for managing everyday " + "finances and building your savings.",
                RequiresIncomeProof = false, IsActive = true
            },
            new BankingProduct
            {
                Id = 2, Name = "Credit Card", Category = "Cards",
                Description = "Explore flexible credit facilities for " + "everyday purchases and expenses.",
                RequiresIncomeProof = true, IsActive = true
            },
            new BankingProduct
            {
                Id = 3, Name = "Personal Loan", Category = "Loans",
                Description = "Apply for personal financing to support " + "your individual financial needs.",
                RequiresIncomeProof = true, IsActive = true
            }
        );
    }
}
