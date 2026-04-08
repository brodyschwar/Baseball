using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Domain.Enums;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Application.Queries.Player.FindPlayerByExternalId;

/// <summary>
/// Internal lookup used by command handlers to enforce cross-player uniqueness on
/// <c>(Source, Value)</c> external identifiers before mutating an aggregate.
/// Returns the owning <see cref="PlayerId"/> if any, or <c>null</c>.
/// Handler implementation lives in Infrastructure and queries the read context directly.
/// </summary>
public record FindPlayerByExternalIdQuery(PlayerExternalIdSource Source, string Value)
    : IQuery<FindPlayerByExternalIdResult>;

public record FindPlayerByExternalIdResult(PlayerId? PlayerId);
