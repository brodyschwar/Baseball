namespace ImportService.Application.Abstractions.Contexts;

/// <summary>
/// Write-side DbContext abstraction used by repositories and <c>ImportRowProcessor</c>.
/// </summary>
public interface IImportDbContext
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
