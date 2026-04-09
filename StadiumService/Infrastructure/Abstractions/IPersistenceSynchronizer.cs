using ErrorOr;

namespace StadiumService.Infrastructure.Abstractions;

/// <summary>
/// Implemented by repositories that hold aggregates in memory until the unit of
/// work calls <see cref="Synchronize"/>, at which point tracked state is flushed
/// into the EF Core change tracker before <c>SaveChangesAsync</c>.
/// </summary>
public interface IPersistenceSynchronizer
{
    ErrorOr<Success> Synchronize();
}
