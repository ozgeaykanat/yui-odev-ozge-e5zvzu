using FinancialTransfer.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace FinancialTransfer.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("customers");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.FullName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(150).IsRequired();
            entity.Property(x => x.PhoneNumber).HasMaxLength(30);
            entity.HasIndex(x => x.Email).IsUnique();
        });

        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("accounts");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.AccountNumber).HasMaxLength(30).IsRequired();
            entity.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            entity.Property(x => x.Balance).HasColumnType("decimal(18,2)").IsRequired();

            entity.HasIndex(x => x.AccountNumber).IsUnique();
            entity.HasIndex(x => x.CustomerId);

            entity.HasOne(x => x.Customer)
                  .WithMany(x => x.Accounts)
                  .HasForeignKey(x => x.CustomerId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.ToTable("transactions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.TransactionNumber).HasMaxLength(50).IsRequired();
            entity.Property(x => x.Amount).HasColumnType("decimal(18,2)").IsRequired();
            entity.Property(x => x.Description).HasMaxLength(250);
            entity.Property(x => x.FailureReason).HasMaxLength(300);

            entity.HasIndex(x => x.TransactionNumber).IsUnique();
            entity.HasIndex(x => new { x.AccountId, x.CreatedAt });
            entity.HasIndex(x => new { x.Status, x.CreatedAt });
            entity.HasIndex(x => x.TransferGroupId);

            entity.HasOne(x => x.Account)
                  .WithMany(x => x.Transactions)
                  .HasForeignKey(x => x.AccountId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}