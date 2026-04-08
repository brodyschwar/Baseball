using TeamService.Application.Abstractions.Messaging;
using TeamService.Domain.Enums;
using TeamService.Domain.ValueObjects;

namespace TeamService.Application.Queries.Team.FindTeamByExternalId;

/// <summary>
/// Internal lookup used by command handlers to enforce cross-team uniqueness on
/// <c>(Source, Value)</c> external identifiers before mutating an aggregate.
/// Returns the owning <see cref="TeamId"/> if any, or <c>null</c>.
/// Handler implementation lives in Infrastructure and queries the read context directly.
/// </summary>
public record FindTeamByExternalIdQuery(TeamExternalIdSource Source, string Value)
    : IQuery<FindTeamByExternalIdResult>;

public record FindTeamByExternalIdResult(TeamId? TeamId);
