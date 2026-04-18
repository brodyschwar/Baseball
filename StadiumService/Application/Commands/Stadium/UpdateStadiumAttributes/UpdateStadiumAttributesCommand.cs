using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Application.Commands.Stadium.UpdateStadiumAttributes;

/// <summary>
/// Renames a stadium. Pass <c>null</c> for <see cref="Name"/> to indicate no change.
///
/// Physical attribute changes (playing surface, roof type, capacity, dimensions) are
/// tracked temporally via <c>RecordStadiumAttributeChangeCommand</c>.
/// </summary>
public record UpdateStadiumAttributesCommand(
    StadiumId StadiumId,
    string?   Name) : ICommand;
