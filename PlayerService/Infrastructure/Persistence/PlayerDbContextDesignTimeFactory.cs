using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PlayerService.Infrastructure.Persistence;

/// <summary>
/// Design-time factory used by <c>dotnet ef</c> tooling. The application's runtime
/// DI graph (Kafka, hosted services, etc.) is not available at design time, so we
/// build a standalone <see cref="PlayerDbContext"/> here. The connection string is
/// only used for provider/version inference during scaffolding — migrations are
/// generated against the model, not against a live database.
/// </summary>
public class PlayerDbContextDesignTimeFactory : IDesignTimeDbContextFactory<PlayerDbContext>
{
    public PlayerDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<PlayerDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=baseball_players;Username=postgres;Password=postgres")
            .Options;

        return new PlayerDbContext(options);
    }
}
