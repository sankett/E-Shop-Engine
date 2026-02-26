using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CartService.Infrastructure.Data;

public class CartDbContextFactory : IDesignTimeDbContextFactory<CartDbContext>
{
    public CartDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<CartDbContext>()
            .UseSqlServer("Server=localhost,1433;Database=CartDb;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True")
            .Options;
        return new CartDbContext(options);
    }
}
