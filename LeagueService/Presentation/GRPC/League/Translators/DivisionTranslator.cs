using Baseball.Contracts.League.V1;
using LeagueService.Infrastructure.Persistence.PersistenceModels;
using LeagueService.Presentation.Abstractions;

namespace LeagueService.Presentation.GRPC.League.Translators;

public sealed class DivisionTranslator : ITranslator<DivisionPersistenceModel, Division>
{
    public Division Translate(DivisionPersistenceModel source) => new()
    {
        DivisionId   = source.Id.ToString(),
        ConferenceId = source.ConferenceId.ToString(),
        Name         = source.Name
    };
}
