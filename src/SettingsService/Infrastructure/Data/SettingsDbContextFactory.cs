using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SettingsService.Infrastructure.Data;

public class SettingsDbContextFactory : IDesignTimeDbContextFactory<SettingsDbContext>
{
    public SettingsDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<SettingsDbContext>()
            .UseSqlServer("Server=localhost,1433;Database=SettingsDb;User Id=sa;Password=YourStrong!Passw0rd;TrustServerCertificate=True")
            .Options;
        return new SettingsDbContext(options);
    }
}
