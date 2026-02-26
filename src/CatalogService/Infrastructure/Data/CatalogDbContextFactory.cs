using CatalogService.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CatalogService.Infrastructure.Data;

/// <summary>
/// Used by dotnet-ef CLI for design-time migrations (dotnet ef migrations add ...).
/// </summary>
public class CatalogDbContextFactory : IDesignTimeDbContextFactory<CatalogDbContext>
{
    public CatalogDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<CatalogDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=localhost,1433;Database=CatalogDb;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=true;");
        return new CatalogDbContext(optionsBuilder.Options);
    }
}
