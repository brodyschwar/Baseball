using Baseball.Contracts.Stadium.V1;
using StadiumService.Infrastructure.Persistence.PersistenceModels;
using StadiumService.Presentation.Abstractions;
using StadiumService.Presentation.Extensions;
using DomainEnums = StadiumService.Domain.Enums;

namespace StadiumService.Presentation.GRPC.Stadium.Translators;

/// <summary>
/// Persistence model → proto <see cref="StadiumSummary"/> message.
/// Used in <c>GetAllStadiums</c> — no dimensions or external IDs.
/// The caller must ensure AttributePeriods is loaded; Type comes from the open period.
/// </summary>
public sealed class StadiumSummaryTranslator : ITranslator<StadiumPersistenceModel, StadiumSummary>
{
    public StadiumSummary Translate(StadiumPersistenceModel source)
    {
        var current = source.AttributePeriods.Single(p => p.EffectiveTo == null);

        return new StadiumSummary
        {
            StadiumId = source.Id.ToString(),
            Name      = source.Name,
            Location  = new Location
            {
                City    = source.LocationCity,
                State   = source.LocationState ?? string.Empty,
                Country = source.LocationCountry
            },
            OpenedOn  = source.OpenedOn.ToProtoDate(),
            ClosedOn  = source.ClosedOn?.ToProtoDate(),
            Type      = ((DomainEnums.RoofType)current.RoofType).ToProto(),
        };
    }
}
