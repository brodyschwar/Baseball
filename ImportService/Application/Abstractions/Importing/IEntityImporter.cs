using ImportService.Domain.Enums;

namespace ImportService.Application.Abstractions.Importing;

/// <summary>
/// Non-generic marker interface. Allows the dispatcher to resolve importers without
/// knowing the DTO type at compile time. Never implement this directly;
/// implement <see cref="IEntityImporter{TRowDto}"/> instead.
/// </summary>
public interface IEntityImporter
{
    EntityType EntityType { get; }
    Task<ImportResult> ValidateAsync(object rowDto, CancellationToken ct);
    Task<ImportResult> ImportAsync(object rowDto, CancellationToken ct);
}

public interface IEntityImporter<in TRowDto> : IEntityImporter
{
    /// <summary>
    /// Read-only validation pass. Checks field constraints and cross-service existence of
    /// parent references. Does NOT issue any create commands.
    /// </summary>
    Task<ImportResult> ValidateAsync(TRowDto row, CancellationToken ct);

    Task<ImportResult> ImportAsync(TRowDto row, CancellationToken ct);
}
