using Baseball.Contracts.League.V1;
using LeagueService.Infrastructure.Persistence.PersistenceModels;
using LeagueService.Presentation.Abstractions;

namespace LeagueService.Presentation.GRPC.League.Translators;

public sealed class ConferenceTranslator(
    ITranslator<DivisionPersistenceModel, Division> _divisionTranslator)
    : ITranslator<ConferencePersistenceModel, Conference>
{
    public Conference Translate(ConferencePersistenceModel source)
    {
        var proto = new Conference
        {
            ConferenceId = source.Id.ToString(),
            Name         = source.Name
        };

        proto.Divisions.AddRange(source.Divisions.Select(_divisionTranslator.Translate));

        return proto;
    }
}
