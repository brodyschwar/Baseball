using Baseball.Contracts.Stadium.V1;
using StadiumService.Infrastructure.Persistence.PersistenceModels;
using StadiumService.Presentation.Abstractions;
using StadiumService.Presentation.Extensions;
using DomainEnums = StadiumService.Domain.Enums;

namespace StadiumService.Presentation.GRPC.Stadium.Translators;

/// <summary>
/// Persistence model → proto <see cref="StadiumSummary"/> message.
/// Used in <c>GetAllStadiums</c> — no dimensions or external IDs.
/// </summary>
public sealed class StadiumSummaryTranslator : ITranslator<StadiumPersistenceModel, StadiumSummary>
{
    public StadiumSummary Translate(StadiumPersistenceModel source) =>
        new()
        {
            StadiumId      = source.Id.ToString(),
            Name           = source.Name,
            Location       = new Location
            {
                City    = source.LocationCity,
                State   = source.LocationState ?? string.Empty,
                Country = source.LocationCountry
            },
            OpenedOn       = source.OpenedOn.ToProtoDate(),
            ClosedOn       = source.ClosedOn?.ToProtoDate(),
            Type           = ((DomainEnums.StadiumType)source.Type).ToProto(),
        };
}
