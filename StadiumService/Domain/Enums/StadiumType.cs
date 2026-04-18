namespace StadiumService.Domain.Enums;

/// <summary>
/// Roof structure of the stadium. A primary input for weather-sensitive prediction features.
/// Tracked as part of <see cref="Stadium.StadiumAttributesPeriod"/> so renovations
/// (e.g. adding a retractable roof) are captured with an effective date.
/// </summary>
public enum RoofType
{
    /// <summary>No roof; fully exposed to weather.</summary>
    OpenAir = 1,

    /// <summary>Permanent enclosed roof; climate-controlled interior.</summary>
    FixedRoof = 2,

    /// <summary>Roof opens and closes; may play in either condition on a given date.</summary>
    RetractableRoof = 3,
}
