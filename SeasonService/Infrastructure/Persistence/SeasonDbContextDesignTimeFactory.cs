using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SeasonService.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used by <c>dotnet ef</c> tooling. The application's runtime
/// DI graph (Kafka, hosted services, etc.) is not available at design time, so we
/// build a standalone <see cref="SeasonDbContext"/> here.
/// </summary>
public class SeasonDbContextDesignTimeFactory : IDesignTimeDbContextFactory<SeasonDbContext>
{
    public SeasonDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<SeasonDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=baseball_seasons;Username=postgres;Password=postgres")
            .Options;

        return new SeasonDbContext(options);
    }
}
