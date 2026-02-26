using CartService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CartService.Infrastructure.Data;

public class CartDbContext(DbContextOptions<CartDbContext> options) : DbContext(options)
{
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartLine> CartLines => Set<CartLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Cart>(e =>
        {
            e.HasKey(c => c.Id);
            e.HasIndex(c => c.UserId).IsUnique();
            e.Property(c => c.UserId).IsRequired().HasMaxLength(450);

            e.HasMany(c => c.Lines)
             .WithOne(l => l.Cart)
             .HasForeignKey(l => l.CartId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CartLine>(e =>
        {
            e.HasKey(l => l.Id);
            e.Property(l => l.ProductName).IsRequired().HasMaxLength(200);
            e.Property(l => l.UnitPrice).HasColumnType("decimal(18,2)");
        });
    }
}
