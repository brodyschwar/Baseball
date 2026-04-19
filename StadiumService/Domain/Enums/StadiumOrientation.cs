namespace StadiumService.Domain.Enums;

/// <summary>
/// Compass direction a batter faces when standing at home plate.
/// Relevant for sun/shadow and wind-direction modeling in prediction features.
/// Eight cardinal and intercardinal points provide sufficient granularity.
/// </summary>
public enum StadiumOrientation
{
    Unspecified = 0,
    N  = 1,
    NE = 2,
    E  = 3,
    SE = 4,
    S  = 5,
    SW = 6,
    W  = 7,
    NW = 8,
}
