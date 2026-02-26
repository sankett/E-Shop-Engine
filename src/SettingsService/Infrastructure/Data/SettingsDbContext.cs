using Microsoft.EntityFrameworkCore;
using SettingsService.Domain.Entities;

namespace SettingsService.Infrastructure.Data;

public class SettingsDbContext(DbContextOptions<SettingsDbContext> options) : DbContext(options)
{
    public DbSet<AppSettings> Settings => Set<AppSettings>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AppSettings>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.StoreName).IsRequired().HasMaxLength(200);
            e.Property(s => s.StoreEmail).HasMaxLength(256);
            e.Property(s => s.DefaultTaxRate).HasColumnType("decimal(5,2)");
        });
    }
}
