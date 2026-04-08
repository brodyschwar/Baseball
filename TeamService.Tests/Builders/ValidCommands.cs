using TeamService.Application.Commands.Team.AddTeamAlias;
using TeamService.Application.Commands.Team.AssignTeamExternalId;
using TeamService.Application.Commands.Team.ChangeTeamIdentity;
using TeamService.Application.Commands.Team.PromoteTeamAliasToPrimary;
using TeamService.Application.Commands.Team.RegisterTeam;
using TeamService.Application.Commands.Team.RemoveTeamAlias;
using TeamService.Application.Commands.Team.RemoveTeamExternalId;
using TeamService.Domain.Enums;
using TeamService.Domain.ValueObjects;

namespace TeamServiceTests.Builders;

public static class ValidCommands
{
    public static RegisterTeamCommand RegisterTeam() => new(
        City:              "Boston",
        Nickname:          "Red Sox",
        Abbreviation:      "BOS",
        EffectiveFrom:     new DateOnly(1901, 4, 26),
        InitialExternalIds: [new TeamExternalId(TeamExternalIdSource.MlbStatsApi, "111")]
    );

    public static ChangeTeamIdentityCommand ChangeTeamIdentity(TeamId? teamId = null) => new(
        TeamId:        teamId ?? TeamId.New(),
        City:          "Washington",
        Nickname:      "Nationals",
        Abbreviation:  "WSN",
        EffectiveFrom: new DateOnly(2005, 4, 4),
        ChangeReason:  IdentityChangeReason.Relocation
    );

    public static AssignTeamExternalIdCommand AssignTeamExternalId(TeamId? teamId = null) => new(
        TeamId:     teamId ?? TeamId.New(),
        ExternalId: new TeamExternalId(TeamExternalIdSource.Retrosheet, "BOS")
    );

    public static RemoveTeamExternalIdCommand RemoveTeamExternalId(TeamId? teamId = null) => new(
        TeamId: teamId ?? TeamId.New(),
        Source: TeamExternalIdSource.Retrosheet
    );

    public static AddTeamAliasCommand AddTeamAlias(TeamId? teamId = null) => new(
        TeamId: teamId ?? TeamId.New(),
        Value:  "Sox",
        Source: "historical"
    );

    public static RemoveTeamAliasCommand RemoveTeamAlias(TeamId? teamId = null, TeamAliasId? aliasId = null) => new(
        TeamId:  teamId ?? TeamId.New(),
        AliasId: aliasId ?? TeamAliasId.New()
    );

    public static PromoteTeamAliasToPrimaryCommand PromoteTeamAliasToPrimary(TeamId? teamId = null, TeamAliasId? aliasId = null) => new(
        TeamId:  teamId ?? TeamId.New(),
        AliasId: aliasId ?? TeamAliasId.New()
    );
}
