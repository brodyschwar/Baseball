using StadiumService.Domain.Enums;
using StadiumService.Domain.Stadium;
using StadiumService.Domain.ValueObjects;

namespace StadiumServiceTests.Builders;

public static class StadiumBuilder
{
    public static Stadium Fenway() =>
        Stadium.Register(
            name: "Fenway Park",
            location: Location.WithState("Boston", "MA", "USA"),
            openedOn: new DateOnly(1912, 4, 20),
            type: StadiumType.OpenAir,
            orientation: StadiumOrientation.NE,
            playingSurface: PlayingSurfaceType.NaturalGrass,
            elevation: 19,
            capacity: 37755,
            dimensions: new FieldDimensions(leftField: 310, center: 420, rightField: 302)).Value;

    public static Stadium Coors() =>
        Stadium.Register(
            name: "Coors Field",
            location: Location.WithState("Denver", "CO", "USA"),
            openedOn: new DateOnly(1995, 4, 26),
            type: StadiumType.OpenAir,
            orientation: StadiumOrientation.NE,
            playingSurface: PlayingSurfaceType.NaturalGrass,
            elevation: 5280,
            capacity: 46897,
            dimensions: new FieldDimensions(leftField: 347, center: 415, rightField: 350, leftCenter: 390, rightCenter: 375)).Value;

    public static Stadium Closed()
    {
        var stadium = Stadium.Register(
            name: "Candlestick Park",
            location: Location.WithState("San Francisco", "CA", "USA"),
            openedOn: new DateOnly(1960, 4, 12),
            type: StadiumType.OpenAir,
            orientation: StadiumOrientation.NW,
            playingSurface: PlayingSurfaceType.ArtificialTurf,
            elevation: 10,
            capacity: 63000).Value;

        stadium.Close(new DateOnly(1999, 12, 31));
        stadium.ClearDomainEvents();
        return stadium;
    }

    public static Stadium NoDimensions() =>
        Stadium.Register(
            name: "Historic Grounds",
            location: Location.WithState("Chicago", "IL", "USA"),
            openedOn: new DateOnly(1880, 5, 1),
            type: StadiumType.OpenAir,
            orientation: StadiumOrientation.S,
            playingSurface: PlayingSurfaceType.NaturalGrass,
            elevation: 579).Value;
}
