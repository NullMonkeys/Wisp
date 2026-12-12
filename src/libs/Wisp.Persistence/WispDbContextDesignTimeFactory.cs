using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Wisp.Persistence;

public sealed class WispDbContextDesignTimeFactory : IDesignTimeDbContextFactory<WispDbContext>
{
    public WispDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<WispDbContext>()
            .UseNpgsql("Host=localhost;Database=wisp")
            .UseSnakeCaseNamingConvention()
            .Options;

        return new WispDbContext(options);
    }
}
