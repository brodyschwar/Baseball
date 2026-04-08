using PlayerService.Domain.Enums;
using PlayerService.Domain.Player;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Tests.Builders;

public static class PlayerBuilder
{
    public static Player Active(string first = "Shohei", string last = "Ohtani") =>
        PlayerService.Domain.Player.Player.Register(
            new FullName(first, last),
            new DateOnly(1994, 7, 5),
            new BirthCity("Oshu", "Japan", "Iwate"),
            BattingHandedness.Left,
            ThrowingHandedness.Right,
            heightInches: 76,
            debutDate: new DateOnly(2018, 3, 29),
            statusEffectiveFrom: new DateOnly(2018, 3, 29)).Value;

    public static Player Retired(string first = "Ichiro", string last = "Suzuki")
    {
        var player = PlayerService.Domain.Player.Player.Register(
            new FullName(first, last),
            new DateOnly(1973, 10, 22),
            new BirthCity("Kasugai", "Japan", "Aichi"),
            BattingHandedness.Left,
            ThrowingHandedness.Right,
            heightInches: 71,
            debutDate: new DateOnly(2001, 4, 2)).Value;

        player.ChangeStatus(PlayerStatus.Retired, new DateOnly(2019, 3, 21));
        player.ClearDomainEvents();
        return player;
    }

    public static Player Deceased(string first = "Lou", string last = "Gehrig")
    {
        var player = PlayerService.Domain.Player.Player.Register(
            new FullName(first, last),
            new DateOnly(1903, 6, 19),
            new BirthCity("New York", "USA", "NY"),
            BattingHandedness.Left,
            ThrowingHandedness.Left,
            heightInches: 73,
            debutDate: new DateOnly(1923, 6, 15),
            statusEffectiveFrom: new DateOnly(1923, 6, 15)).Value;

        player.ChangeStatus(PlayerStatus.Deceased, new DateOnly(1941, 6, 2));
        player.ClearDomainEvents();
        return player;
    }
}
