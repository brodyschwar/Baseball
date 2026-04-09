using ErrorOr;
using LeagueService.Infrastructure.Abstractions.Mapping;
using LeagueService.Infrastructure.Persistence.PersistenceModels;
using DomainLeague = LeagueService.Domain.League.League;

namespace LeagueService.Infrastructure.Persistence.Mappers;

/// <summary>
/// Domain → persistence mapper. Mutates the persistence model in place. Child
/// collections are reconciled by clearing and repopulating: when the persistence
/// model was loaded with <c>.Include()</c>, EF Core's change tracker observes the
/// difference between the original and the new collection and emits the right
/// INSERT/UPDATE/DELETE statements at <c>SaveChanges</c>.
/// </summary>
public sealed class LeagueMapper : IMapper<DomainLeague, LeaguePersistenceModel>
{
    public ErrorOr<Success> Map(DomainLeague aggregate, LeaguePersistenceModel model)
    {
        model.Id           = aggregate.Id.Value;
        model.Name         = aggregate.Name;
        model.Abbreviation = aggregate.Abbreviation;

        ReconcileStructures(aggregate, model);
        ReconcileExternalIds(aggregate, model);

        return Result.Success;
    }

    private static void ReconcileStructures(DomainLeague aggregate, LeaguePersistenceModel model)
    {
        var desired = aggregate.Structures.ToDictionary(s => s.Id.Value);

        model.Structures.RemoveAll(existing => !desired.ContainsKey(existing.Id));

        foreach (var existing in model.Structures)
        {
            var domainStructure = desired[existing.Id];
            existing.LeagueId      = aggregate.Id.Value;
            existing.EffectiveFrom = domainStructure.EffectiveFrom;
            existing.EffectiveTo   = domainStructure.EffectiveTo;

            ReconcileConferences(aggregate, domainStructure, existing);
        }

        var existingIds = model.Structures.Select(s => s.Id).ToHashSet();
        foreach (var structure in aggregate.Structures)
        {
            if (existingIds.Contains(structure.Id.Value)) continue;

            var structureModel = new LeagueStructurePersistenceModel
            {
                Id            = structure.Id.Value,
                LeagueId      = aggregate.Id.Value,
                EffectiveFrom = structure.EffectiveFrom,
                EffectiveTo   = structure.EffectiveTo,
            };
            ReconcileConferences(aggregate, structure, structureModel);
            model.Structures.Add(structureModel);
        }
    }

    private static void ReconcileConferences(
        DomainLeague aggregate,
        Domain.League.LeagueStructure domainStructure,
        LeagueStructurePersistenceModel structureModel)
    {
        var desired = domainStructure.Conferences.ToDictionary(c => c.Id.Value);

        structureModel.Conferences.RemoveAll(existing => !desired.ContainsKey(existing.Id));

        foreach (var existing in structureModel.Conferences)
        {
            var domainConference = desired[existing.Id];
            existing.StructureId = domainStructure.Id.Value;
            existing.LeagueId    = aggregate.Id.Value;
            existing.Name        = domainConference.Name;

            ReconcileDivisions(aggregate, domainStructure, domainConference, existing);
        }

        var existingIds = structureModel.Conferences.Select(c => c.Id).ToHashSet();
        foreach (var conference in domainStructure.Conferences)
        {
            if (existingIds.Contains(conference.Id.Value)) continue;

            var conferenceModel = new ConferencePersistenceModel
            {
                Id          = conference.Id.Value,
                StructureId = domainStructure.Id.Value,
                LeagueId    = aggregate.Id.Value,
                Name        = conference.Name,
            };
            ReconcileDivisions(aggregate, domainStructure, conference, conferenceModel);
            structureModel.Conferences.Add(conferenceModel);
        }
    }

    private static void ReconcileDivisions(
        DomainLeague aggregate,
        Domain.League.LeagueStructure domainStructure,
        Domain.League.Conference domainConference,
        ConferencePersistenceModel conferenceModel)
    {
        var desired = domainConference.Divisions.ToDictionary(d => d.Id.Value);

        conferenceModel.Divisions.RemoveAll(existing => !desired.ContainsKey(existing.Id));

        foreach (var existing in conferenceModel.Divisions)
        {
            var domainDivision = desired[existing.Id];
            existing.ConferenceId = domainConference.Id.Value;
            existing.StructureId  = domainStructure.Id.Value;
            existing.LeagueId     = aggregate.Id.Value;
            existing.Name         = domainDivision.Name;
        }

        var existingIds = conferenceModel.Divisions.Select(d => d.Id).ToHashSet();
        foreach (var division in domainConference.Divisions)
        {
            if (existingIds.Contains(division.Id.Value)) continue;

            conferenceModel.Divisions.Add(new DivisionPersistenceModel
            {
                Id           = division.Id.Value,
                ConferenceId = domainConference.Id.Value,
                StructureId  = domainStructure.Id.Value,
                LeagueId     = aggregate.Id.Value,
                Name         = division.Name,
            });
        }
    }

    private static void ReconcileExternalIds(DomainLeague aggregate, LeaguePersistenceModel model)
    {
        var desired = aggregate.ExternalIds.ToDictionary(e => (int)e.Source);

        model.ExternalIds.RemoveAll(existing => !desired.ContainsKey(existing.Source));

        foreach (var existing in model.ExternalIds)
        {
            var domainId = desired[existing.Source];
            existing.LeagueId = aggregate.Id.Value;
            existing.Value    = domainId.Value;
        }

        var existingSources = model.ExternalIds.Select(e => e.Source).ToHashSet();
        foreach (var ext in aggregate.ExternalIds)
        {
            if (existingSources.Contains((int)ext.Source)) continue;
            model.ExternalIds.Add(new LeagueExternalIdPersistenceModel
            {
                LeagueId = aggregate.Id.Value,
                Source   = (int)ext.Source,
                Value    = ext.Value,
            });
        }
    }
}
