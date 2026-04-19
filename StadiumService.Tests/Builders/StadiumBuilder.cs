using StadiumService.Domain.Enums;
using StadiumService.Domain.Stadium;
using StadiumService.Domain.ValueObjects;

namespace StadiumServiceTests.Builders;

public static class StadiumBuilder
{
    public static Stadium Fenway() =>
        Stadium.Register(
            name:        "Fenway Park",
            location:    Location.WithState("Boston", "MA", "USA"),
            openedOn:    new DateOnly(1912, 4, 20),
            orientation: StadiumOrientation.NE,
            elevation:   19,
            attributePeriods:
            [
                new AttributePeriodInput(
                    new DateOnly(1912, 4, 20),
                    PlayingSurfaceType.NaturalGrass,
                    RoofType.OpenAir,
                    Capacity:   37755,
                    Dimensions: new FieldDimensions(leftField: 310, center: 420, rightField: 302))
            ]).Value;

    public static Stadium Coors() =>
        Stadium.Register(
            name:        "Coors Field",
            location:    Location.WithState("Denver", "CO", "USA"),
            openedOn:    new DateOnly(1995, 4, 26),
            orientation: StadiumOrientation.NE,
            elevation:   5280,
            attributePeriods:
            [
                new AttributePeriodInput(
                    new DateOnly(1995, 4, 26),
                    PlayingSurfaceType.NaturalGrass,
                    RoofType.OpenAir,
                    Capacity:   46897,
                    Dimensions: new FieldDimensions(leftField: 347, center: 415, rightField: 350,
                                                    leftCenter: 390, rightCenter: 375))
            ]).Value;

    public static Stadium Closed()
    {
        var stadium = Stadium.Register(
            name:        "Candlestick Park",
            location:    Location.WithState("San Francisco", "CA", "USA"),
            openedOn:    new DateOnly(1960, 4, 12),
            orientation: StadiumOrientation.NW,
            elevation:   10,
            attributePeriods:
            [
                new AttributePeriodInput(
                    new DateOnly(1960, 4, 12),
                    PlayingSurfaceType.ArtificialTurf,
                    RoofType.OpenAir,
                    Capacity:   63000,
                    Dimensions: null)
            ]).Value;

        stadium.Close(new DateOnly(1999, 12, 31));
        stadium.ClearDomainEvents();
        return stadium;
    }

    public static Stadium NoDimensions() =>
        Stadium.Register(
            name:        "Historic Grounds",
            location:    Location.WithState("Chicago", "IL", "USA"),
            openedOn:    new DateOnly(1880, 5, 1),
            orientation: StadiumOrientation.S,
            elevation:   579,
            attributePeriods:
            [
                new AttributePeriodInput(
                    new DateOnly(1880, 5, 1),
                    PlayingSurfaceType.NaturalGrass,
                    RoofType.OpenAir,
                    Capacity:   null,
                    Dimensions: null)
            ]).Value;

    /// <summary>
    /// Returns a Fenway instance with two attribute periods:
    /// an initial period from 1912-04-20 and a second period from <paramref name="changeDate"/>.
    /// </summary>
    public static Stadium FenwayWithAttributeChange(
        DateOnly? changeDate = null,
        PlayingSurfaceType surface  = PlayingSurfaceType.ArtificialTurf,
        RoofType roofType           = RoofType.OpenAir)
    {
        var stadium = Fenway();
        stadium.RecordAttributeChange(
            changeDate ?? new DateOnly(1970, 4, 1),
            surface,
            roofType,
            capacity:   37755,
            dimensions: new FieldDimensions(310, 420, 302));
        stadium.ClearDomainEvents();
        return stadium;
    }
}
