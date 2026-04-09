using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LeagueService.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used by <c>dotnet ef</c> tooling. The application's runtime
/// DI graph (Kafka, hosted services, etc.) is not available at design time, so we
/// build a standalone <see cref="LeagueDbContext"/> here. The connection string is
/// only used for provider/version inference during scaffolding — migrations are
/// generated against the model, not against a live database.
/// </summary>
public class LeagueDbContextDesignTimeFactory : IDesignTimeDbContextFactory<LeagueDbContext>
{
    public LeagueDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<LeagueDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=baseball_leagues;Username=postgres;Password=postgres")
            .Options;

        return new LeagueDbContext(options);
    }
}
