using Baseball.Contracts.League.V1;
using LeagueService.Infrastructure.Persistence.PersistenceModels;
using LeagueService.Presentation.Abstractions;
using LeagueService.Presentation.Extensions;

namespace LeagueService.Presentation.GRPC.League.Translators;

public sealed class LeagueStructureTranslator(
    ITranslator<ConferencePersistenceModel, Conference> _conferenceTranslator)
    : ITranslator<LeagueStructurePersistenceModel, LeagueStructure>
{
    public LeagueStructure Translate(LeagueStructurePersistenceModel source)
    {
        var proto = new LeagueStructure
        {
            StructureId   = source.Id.ToString(),
            EffectiveFrom = source.EffectiveFrom.ToProtoDate(),
            EffectiveTo   = source.EffectiveTo.ToProtoDateOrUnset()
        };

        proto.Conferences.AddRange(source.Conferences.Select(_conferenceTranslator.Translate));

        return proto;
    }
}
