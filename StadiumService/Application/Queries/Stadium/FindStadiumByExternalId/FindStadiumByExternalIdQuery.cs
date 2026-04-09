using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Domain.Enums;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Application.Queries.Stadium.FindStadiumByExternalId;

/// <summary>
/// Identity-resolution query: given a source + value pair, returns the owning
/// <see cref="StadiumId"/> or null if no stadium has that external id.
/// Used by ingestion pipelines to canonicalize external stadium identifiers.
/// </summary>
public record FindStadiumByExternalIdQuery(
    StadiumExternalIdSource Source,
    string Value) : IQuery<FindStadiumByExternalIdResult>;

public record FindStadiumByExternalIdResult(StadiumId? StadiumId);
