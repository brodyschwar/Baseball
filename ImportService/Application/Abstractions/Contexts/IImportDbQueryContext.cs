using ImportService.Application.Models;

namespace ImportService.Application.Abstractions.Contexts;

/// <summary>
/// Read-side DbContext abstraction used by query handlers.
/// Implementations must return AsNoTracking queryables so query handlers cannot
/// pollute the EF change tracker.
/// </summary>
public interface IImportDbQueryContext
{
    IQueryable<ImportJobDto> ImportJobs { get; }
    IQueryable<ImportRowDto> ImportRows { get; }
}
