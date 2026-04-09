using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace StadiumService.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used by <c>dotnet ef</c> tooling. The application's runtime
/// DI graph (Kafka, hosted services, etc.) is not available at design time, so we
/// build a standalone <see cref="StadiumDbContext"/> here. The connection string is
/// only used for provider/version inference — migrations are generated against the
/// model, not a live database.
/// </summary>
public class StadiumDbContextDesignTimeFactory : IDesignTimeDbContextFactory<StadiumDbContext>
{
    public StadiumDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<StadiumDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=baseball_stadiums;Username=postgres;Password=postgres")
            .Options;

        return new StadiumDbContext(options);
    }
}
