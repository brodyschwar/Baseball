using Baseball.Contracts.Stadium.V1;
using PlayingSurfaceType = Baseball.Contracts.Stadium.V1.PlayingSurfaceType;
using StadiumType = Baseball.Contracts.Stadium.V1.StadiumType;

namespace ImportService.Infrastructure.Scripts.Definitions.SeamheadsStadium;

internal sealed record SeamheadsAttributeSet(
    PlayingSurfaceType PlayingSurface,
    StadiumType        RoofType,
    int?               Capacity,
    FieldDimensions?   Dimensions);
