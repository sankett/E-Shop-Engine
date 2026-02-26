using Microsoft.EntityFrameworkCore;
using PaymentService.Domain.Entities;

namespace PaymentService.Infrastructure.Data;

public class PaymentDbContext(DbContextOptions<PaymentDbContext> options) : DbContext(options)
{
    public DbSet<PaymentRecord> Payments => Set<PaymentRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<PaymentRecord>(e =>
        {
            e.HasKey(p => p.Id);
            e.HasIndex(p => p.TransactionId).IsUnique();
            e.Property(p => p.TransactionId).IsRequired().HasMaxLength(200);
            e.Property(p => p.UserId).IsRequired().HasMaxLength(450);
            e.Property(p => p.Amount).HasColumnType("decimal(18,2)");
            e.Property(p => p.Currency).HasMaxLength(10);
            e.Property(p => p.Status).HasConversion<string>();
        });
    }
}
