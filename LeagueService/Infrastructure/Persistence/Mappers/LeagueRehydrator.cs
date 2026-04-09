using ErrorOr;
using LeagueService.Domain.Enums;
using LeagueService.Domain.League;
using LeagueService.Domain.ValueObjects;
using LeagueService.Infrastructure.Abstractions.Mapping;
using LeagueService.Infrastructure.Persistence.PersistenceModels;
using DomainLeague = LeagueService.Domain.League.League;

namespace LeagueService.Infrastructure.Persistence.Mappers;

/// <summary>
/// Reconstructs the <see cref="DomainLeague"/> aggregate from its persisted form via
/// <see cref="DomainLeague.Rehydrate"/>. Does not raise any domain events.
/// </summary>
public sealed class LeagueRehydrator : IRehydrator<LeaguePersistenceModel, DomainLeague>
{
    public ErrorOr<DomainLeague> Rehydrate(LeaguePersistenceModel model)
    {
        var structures = model.Structures
            .Select(RehydrateStructure)
            .ToList();

        var externalIds = model.ExternalIds
            .Select(e => new LeagueExternalId((LeagueExternalIdSource)e.Source, e.Value))
            .ToList();

        return DomainLeague.Rehydrate(
            id:           LeagueId.FromGuid(model.Id),
            name:         model.Name,
            abbreviation: model.Abbreviation,
            structures:   structures,
            externalIds:  externalIds);
    }

    private static LeagueStructure RehydrateStructure(LeagueStructurePersistenceModel model)
    {
        var conferences = model.Conferences
            .Select(RehydrateConference)
            .ToList();

        return new LeagueStructure(
            LeagueStructureId.FromGuid(model.Id),
            model.EffectiveFrom,
            model.EffectiveTo,
            conferences);
    }

    private static Conference RehydrateConference(ConferencePersistenceModel model)
    {
        var divisions = model.Divisions
            .Select(RehydrateDivision)
            .ToList();

        return new Conference(
            ConferenceId.FromGuid(model.Id),
            model.Name,
            divisions);
    }

    private static Division RehydrateDivision(DivisionPersistenceModel model)
    {
        return new Division(
            DivisionId.FromGuid(model.Id),
            ConferenceId.FromGuid(model.ConferenceId),
            model.Name);
    }
}
