using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ImportService.Infrastructure.Persistence;

public class ImportDbContextDesignTimeFactory : IDesignTimeDbContextFactory<ImportDbContext>
{
    public ImportDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<ImportDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=baseball_import;Username=postgres;Password=postgres")
            .Options;

        return new ImportDbContext(options);
    }
}
