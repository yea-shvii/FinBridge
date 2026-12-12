using FinBridge.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FinBridge.Data;

public class ApplicationDbContext : IdentityDbContext
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<CustomerProfile> CustomerProfiles
        => Set<CustomerProfile>();

    public DbSet<BankingProduct> BankingProducts
        => Set<BankingProduct>();

        public DbSet<BankingApplication> BankingApplications
    => Set<BankingApplication>();

public DbSet<KycDocument> KycDocuments
    => Set<KycDocument>();

public DbSet<ApplicationHistory> ApplicationHistories
    => Set<ApplicationHistory>();

    protected override void OnModelCreating(
        ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<BankingProduct>().HasData(

            new BankingProduct
            {
                Id = 1,
                Name = "Savings Account",
                Category = "Accounts",
                Description =
                    "A convenient account for managing everyday " +
                    "finances and building your savings.",
                RequiresIncomeProof = false,
                IsActive = true
            },

            new BankingProduct
            {
                Id = 2,
                Name = "Credit Card",
                Category = "Cards",
                Description =
                    "Explore flexible credit facilities for " +
                    "everyday purchases and expenses.",
                RequiresIncomeProof = true,
                IsActive = true
            },

            new BankingProduct
            {
                Id = 3,
                Name = "Personal Loan",
                Category = "Loans",
                Description =
                    "Apply for personal financing to support " +
                    "your individual financial needs.",
                RequiresIncomeProof = true,
                IsActive = true
            }
        );
    }
}