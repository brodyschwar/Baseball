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
            debutDate: new DateOnly(2018, 3, 29)).Value;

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
        player.ClearDomainEvents(); // Clear events from creation/status change
        return player;
    }
}
