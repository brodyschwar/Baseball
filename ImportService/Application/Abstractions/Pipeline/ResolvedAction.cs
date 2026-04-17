using ImportService.Domain.Enums;

namespace ImportService.Application.Abstractions.Pipeline;

/// <summary>
/// The intermediate value produced by the Resolve phase and consumed by the Load phase.
/// Carries both the decision and all data needed to execute it — so the Load phase
/// makes no independent decisions.
/// </summary>
public abstract record ResolvedAction(EntityType EntityType);

/// <summary>Issue a create command to the target service.</summary>
public record CreateAction(EntityType EntityType, object Command) : ResolvedAction(EntityType);

/// <summary>Issue an update command to the target service.</summary>
public record UpdateAction(EntityType EntityType, object Command) : ResolvedAction(EntityType);

/// <summary>Entity already exists; no write needed. Counts as succeeded.</summary>
public record SkipAction(EntityType EntityType, string Reason) : ResolvedAction(EntityType);

/// <summary>This item cannot be imported. Counts as failed.</summary>
public record FailAction(EntityType EntityType, string Reason) : ResolvedAction(EntityType);
