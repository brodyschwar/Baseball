using Baseball.Contracts.League.V1;
using LeagueService.Infrastructure.Persistence.PersistenceModels;
using LeagueService.Presentation.Abstractions;
using LeagueService.Presentation.Extensions;
using DomainSource = LeagueService.Domain.Enums.LeagueExternalIdSource;
using ProtoLeague = Baseball.Contracts.League.V1.League;

namespace LeagueService.Presentation.GRPC.League.Translators;

public sealed class LeagueTranslator(
    ITranslator<LeagueStructurePersistenceModel, LeagueStructure> _structureTranslator)
    : ITranslator<LeaguePersistenceModel, ProtoLeague>
{
    public ProtoLeague Translate(LeaguePersistenceModel source)
    {
        var proto = new ProtoLeague
        {
            LeagueId    = source.Id.ToString(),
            Name        = source.Name,
            Abbreviation = source.Abbreviation
        };

        proto.Structures.AddRange(
            source.Structures
                .OrderBy(s => s.EffectiveFrom)
                .Select(_structureTranslator.Translate));

        proto.ExternalIds.AddRange(source.ExternalIds.Select(e => new LeagueExternalId
        {
            Source = ((DomainSource)e.Source).ToProto(),
            Value  = e.Value
        }));

        return proto;
    }
}
