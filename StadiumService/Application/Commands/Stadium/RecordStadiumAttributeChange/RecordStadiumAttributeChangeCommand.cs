using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Application.Commands.Stadium.RecordStadiumAttributeChange;

/// <summary>
/// Opens a new <c>StadiumAttributesPeriod</c> effective from <see cref="EffectiveFrom"/>.
/// All four physical attributes must be supplied as a complete snapshot — there is no
/// partial update. The current open period is automatically closed at <see cref="EffectiveFrom"/>.
/// Raises <c>StadiumAttributesPeriodOpened</c>.
/// </summary>
public record RecordStadiumAttributeChangeCommand(
    StadiumId          StadiumId,
    DateOnly           EffectiveFrom,
    PlayingSurfaceType PlayingSurface,
    RoofType           RoofType,
    int?               Capacity,
    FieldDimensions?   Dimensions) : ICommand;
