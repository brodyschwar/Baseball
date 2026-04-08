using PlayerService.Domain.Player;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Tests.Builders;

public static class PlayerAliasBuilder
{
    public static PlayerAlias Primary(string first = "Shohei", string last = "Ohtani") =>
        new PlayerAlias(
            PlayerAliasId.New(),
            new FullName(first, last).Display,
            source: null,
            isPrimary: true);

    public static PlayerAlias Nickname(string nickname = "Sho-time", string? source = "manual") =>
        new PlayerAlias(
            PlayerAliasId.New(),
            nickname,
            source: source,
            isPrimary: false);
}
