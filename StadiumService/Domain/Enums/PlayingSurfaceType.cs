namespace StadiumService.Domain.Enums;

/// <summary>
/// Type of playing surface. Affects ground-ball speed and bounce characteristics,
/// which feed into run-environment and park-factor models.
/// </summary>
public enum PlayingSurfaceType
{
    /// <summary>Natural turf; slower ground balls, more field variation.</summary>
    NaturalGrass = 1,

    /// <summary>Synthetic carpet; faster ground balls, truer bounces.</summary>
    ArtificialTurf = 2,

    /// <summary>
    /// Natural grass reinforced with synthetic fibers (e.g. Desso GrassMaster).
    /// Plays closer to natural grass but is measurably distinct.
    /// </summary>
    Hybrid = 3,
}
