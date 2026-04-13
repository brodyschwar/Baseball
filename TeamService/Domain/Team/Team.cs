using ErrorOr;
using TeamService.Domain.Enums;
using TeamService.Domain.Events;
using TeamService.Domain.ValueObjects;

namespace TeamService.Domain.Team;

/// <summary>
/// Aggregate root for a baseball franchise. Owns the enduring identity of the franchise
/// — the thread of continuity that persists across relocations, rebrands, and name
/// changes. The <see cref="TeamId"/> is stable for the franchise's entire existence.
///
/// The primary downstream contract: given a <see cref="TeamId"/> and a date, return
/// the identity (city, nickname, abbreviation) that was in effect on that date.
///
/// There is no <c>Name</c> property directly on this root. All name-shaped access goes
/// through <see cref="CurrentIdentity"/> or <see cref="GetIdentityOn"/>. This forces
/// callers to be explicit about the point in time they want.
///
/// Mutating methods return <see cref="ErrorOr{T}"/> for expected failures. Constructor
/// invariant violations throw <see cref="DomainException"/> — those are reachable only
/// via a bug in the factory or the rehydrator, never via user input.
/// </summary>
public class Team : AggregateRoot<TeamId>
{
    #region Fields

    private readonly List<TeamIdentityPeriod> _identityHistory;
    private readonly List<TeamAlias> _aliases;
    private readonly List<TeamExternalId> _externalIds;

    #endregion

    #region Constructor

    private Team(
        TeamId id,
        IEnumerable<TeamIdentityPeriod> identityHistory,
        IEnumerable<TeamAlias> aliases,
        IEnumerable<TeamExternalId> externalIds)
        : base(id)
    {
        _identityHistory = identityHistory.OrderBy(p => p.EffectiveFrom).ToList();
        _aliases = aliases.ToList();
        _externalIds = externalIds.ToList();

        ValidateInvariants();
    }

    #endregion

    #region Builder

    /// <summary>
    /// Fluent builder for constructing <see cref="Team"/> instances. Use
    /// <see cref="New"/> to start a new aggregate (ID minted on <see cref="Build"/>)
    /// or supply an existing ID via <see cref="WithId"/> for rehydration from persistence.
    ///
    /// Prefer the <see cref="Register"/> and <see cref="Rehydrate"/> factory methods
    /// for the two standard construction paths; use the builder directly only when
    /// constructing test fixtures or when neither factory fits.
    /// </summary>
    public sealed class Builder
    {
        private TeamId? _id;
        private IEnumerable<TeamIdentityPeriod> _identityHistory = [];
        private IEnumerable<TeamAlias> _aliases = [];
        private IEnumerable<TeamExternalId> _externalIds = [];

        private Builder() { }

        /// <summary>Creates a new builder. Call <see cref="Build"/> when done.</summary>
        public static Builder New() => new();

        /// <summary>Sets the team ID. When omitted, <see cref="Build"/> mints a new GUID.</summary>
        public Builder WithId(TeamId id) { _id = id; return this; }

        public Builder WithIdentityHistory(IEnumerable<TeamIdentityPeriod> history) { _identityHistory = history; return this; }
        public Builder WithAliases(IEnumerable<TeamAlias> aliases) { _aliases = aliases; return this; }
        public Builder WithExternalIds(IEnumerable<TeamExternalId> externalIds) { _externalIds = externalIds; return this; }

        /// <summary>
        /// Constructs the <see cref="Team"/> aggregate. Throws <see cref="DomainException"/>
        /// if the accumulated state violates any invariant.
        /// </summary>
        public Team Build() => new(_id ?? TeamId.New(), _identityHistory, _aliases, _externalIds);
    }

    #endregion

    #region Factories

    /// <summary>
    /// Registers a brand-new franchise. Creates the founding
    /// <see cref="TeamIdentityPeriod"/> with <c>ChangeReason = null</c>, seeds the
    /// primary alias from the full name, and raises <see cref="TeamRegistered"/>.
    /// </summary>
    public static ErrorOr<Team> Register(
        string? city,
        string nickname,
        string abbreviation,
        DateOnly effectiveFrom,
        IEnumerable<TeamExternalId>? initialExternalIds = null,
        TimeProvider? timeProvider = null)
    {
        var seededExternalIds = (initialExternalIds ?? Array.Empty<TeamExternalId>()).ToList();
        EnsureNoDuplicateExternalIds(seededExternalIds);

        var foundingPeriod = new TeamIdentityPeriod(
            TeamIdentityPeriodId.New(),
            city,
            nickname,
            abbreviation,
            changeReason: null,
            effectiveFrom,
            effectiveTo: null);

        var fullName = foundingPeriod.FullName;
        var primaryAlias = new TeamAlias(TeamAliasId.New(), fullName, source: null, isPrimary: true);

        var team = Builder.New()
            .WithIdentityHistory([foundingPeriod])
            .WithAliases([primaryAlias])
            .WithExternalIds(seededExternalIds)
            .Build();

        team.Raise(new TeamRegistered(
            team.Id,
            city,
            nickname,
            abbreviation,
            effectiveFrom,
            seededExternalIds,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));

        return team;
    }

    /// <summary>
    /// Reconstructs a <see cref="Team"/> from persisted state. Does not raise any
    /// domain events. Used by Infrastructure rehydrators; do not call from Application
    /// or Presentation code.
    /// </summary>
    public static Team Rehydrate(
        TeamId id,
        IEnumerable<TeamIdentityPeriod> identityHistory,
        IEnumerable<TeamAlias> aliases,
        IEnumerable<TeamExternalId> externalIds)
    {
        var team = Builder.New()
            .WithId(id)
            .WithIdentityHistory(identityHistory)
            .WithAliases(aliases)
            .WithExternalIds(externalIds)
            .Build();
        team.ClearDomainEvents();
        return team;
    }

    #endregion

    #region Properties

    public IReadOnlyList<TeamIdentityPeriod> IdentityHistory => _identityHistory.AsReadOnly();
    public IReadOnlyList<TeamAlias> Aliases => _aliases.AsReadOnly();
    public IReadOnlyList<TeamExternalId> ExternalIds => _externalIds.AsReadOnly();

    /// <summary>The <see cref="TeamIdentityPeriod"/> with <c>EffectiveTo == null</c>.</summary>
    public TeamIdentityPeriod CurrentIdentity => _identityHistory.Single(p => p.IsOpen);

    /// <summary>
    /// The full display name from the open identity period:
    /// "{City} {Nickname}" or just "{Nickname}" when City is null.
    /// </summary>
    public string CurrentFullName => CurrentIdentity.FullName;

    /// <summary>The abbreviation from the open identity period.</summary>
    public string CurrentAbbreviation => CurrentIdentity.Abbreviation;

    #endregion

    #region Behaviour Methods

    /// <summary>
    /// Records a franchise identity change (relocation or rebrand). Closes the current
    /// open period at <paramref name="effectiveFrom"/> and opens a new one with the
    /// provided attributes. Future dates are allowed (teams may pre-announce rebrands).
    ///
    /// Auto-preserves the old full name as a non-primary alias so historical feed data
    /// that uses the old name continues to resolve via the alias ledger. The caller may
    /// explicitly remove it afterwards if unwanted.
    ///
    /// Rewrites the primary alias to the new full name.
    /// </summary>
    public ErrorOr<Success> ChangeIdentity(
        string? city,
        string nickname,
        string abbreviation,
        DateOnly effectiveFrom,
        IdentityChangeReason changeReason,
        TimeProvider? timeProvider = null)
    {
        var current = CurrentIdentity;

        if (effectiveFrom < current.EffectiveFrom)
            return TeamDomainErrors.IdentityChangeEffectiveTooEarly;

        var oldFullName = current.FullName;
        var oldCity = current.City;
        var oldNickname = current.Nickname;
        var oldAbbreviation = current.Abbreviation;

        // Close the current open period and open the new one.
        current.Close(effectiveFrom);
        var newPeriod = new TeamIdentityPeriod(
            TeamIdentityPeriodId.New(),
            city,
            nickname,
            abbreviation,
            changeReason,
            effectiveFrom,
            effectiveTo: null);
        _identityHistory.Add(newPeriod);

        var newFullName = newPeriod.FullName;

        // Preserve the old full name in the alias ledger as a non-primary alias.
        // We check only non-primary aliases: the primary alias currently holds the old
        // full name but is about to be rewritten, so it would not survive as a pointer
        // to the old identity without this preservation step.
        var oldNormalized = NameNormalization.Normalize(oldFullName);
        if (!_aliases.Any(a => !a.IsPrimary && a.NormalizedValue == oldNormalized))
            _aliases.Add(new TeamAlias(TeamAliasId.New(), oldFullName, source: null, isPrimary: false));

        // Rewrite the primary alias to reflect the new full name. If a non-primary alias
        // already holds the new full name (e.g., a future rename back to a historical
        // identity), remove it first so we don't end up with a duplicate normalized value.
        var primary = _aliases.SingleOrDefault(a => a.IsPrimary);
        if (primary is null) return TeamDomainErrors.PrimaryAliasInvariantViolated;
        var newNormalized = NameNormalization.Normalize(newFullName);
        var collidingAlias = _aliases.FirstOrDefault(a => !a.IsPrimary && a.NormalizedValue == newNormalized);
        if (collidingAlias is not null)
            _aliases.Remove(collidingAlias);

        primary.RewriteValue(newFullName);

        Raise(new TeamIdentityChanged(
            Id,
            oldCity, oldNickname, oldAbbreviation,
            city, nickname, abbreviation,
            effectiveFrom, changeReason,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));

        return Result.Success;
    }

    /// <summary>
    /// Assigns an external identifier from a known source. Idempotent on exact match.
    /// Returns a conflict error if a different value already exists for the same source.
    /// Cross-team uniqueness is enforced at the Application/Infrastructure boundary.
    /// </summary>
    public ErrorOr<Success> AssignExternalId(TeamExternalId externalId, TimeProvider? timeProvider = null)
    {
        if (_externalIds.Any(e => e.Source == externalId.Source && e.Value == externalId.Value))
            return Result.Success; // idempotent

        if (_externalIds.Any(e => e.Source == externalId.Source))
            return TeamDomainErrors.ExternalIdSourceTaken(externalId.Source);

        _externalIds.Add(externalId);
        Raise(new TeamExternalIdAssigned(
            Id, externalId.Source, externalId.Value,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return Result.Success;
    }

    /// <summary>Removes the external id for the given source, if present. Idempotent.</summary>
    public ErrorOr<Success> RemoveExternalId(TeamExternalIdSource source, TimeProvider? timeProvider = null)
    {
        var existing = _externalIds.FirstOrDefault(e => e.Source == source);
        if (existing is null) return Result.Success;

        _externalIds.Remove(existing);
        Raise(new TeamExternalIdRemoved(
            Id, existing.Source, existing.Value,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return Result.Success;
    }

    /// <summary>
    /// Adds a non-primary alias. Idempotent against the normalized form: re-adding an
    /// existing alias is a no-op and returns the existing alias id.
    /// </summary>
    /// <remarks>
    /// Idempotency contract: if an alias with the same normalized form already exists, this
    /// method returns the existing <see cref="TeamAliasId"/> and raises no event. Callers
    /// cannot distinguish "added" from "already existed" by return value alone — both paths
    /// return the alias id. If downstream consumers rely on <c>TeamAliasAdded</c> events to
    /// replicate alias state, a duplicate call will produce no event and the consumer will not
    /// be notified. This is intentional: the alias ledger is the source of truth; callers
    /// should read the alias collection rather than counting events.
    /// </remarks>
    public ErrorOr<TeamAliasId> AddAlias(string value, string? source = null, TimeProvider? timeProvider = null)
    {
        var alias = new TeamAlias(TeamAliasId.New(), value, source, isPrimary: false);

        var existing = _aliases.FirstOrDefault(a => a.NormalizedValue == alias.NormalizedValue);
        if (existing is not null)
            return existing.Id;

        _aliases.Add(alias);
        Raise(new TeamAliasAdded(
            Id, alias.Id, alias.Value, alias.NormalizedValue, alias.Source, alias.IsPrimary,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return alias.Id;
    }

    /// <summary>Removes an alias by id. The primary alias cannot be removed. Idempotent.</summary>
    public ErrorOr<Success> RemoveAlias(TeamAliasId aliasId, TimeProvider? timeProvider = null)
    {
        var alias = _aliases.FirstOrDefault(a => a.Id.Equals(aliasId));
        if (alias is null) return Result.Success;

        if (alias.IsPrimary)
            return TeamDomainErrors.CannotRemovePrimaryAlias;

        _aliases.Remove(alias);
        Raise(new TeamAliasRemoved(Id, aliasId, (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return Result.Success;
    }

    /// <summary>
    /// Promotes an existing alias to primary, demoting the current primary. Idempotent.
    /// Note: this does not update the identity period's full name — use
    /// <see cref="ChangeIdentity"/> to change the canonical name.
    /// </summary>
    public ErrorOr<Success> PromoteAliasToPrimary(TeamAliasId aliasId, TimeProvider? timeProvider = null)
    {
        var alias = _aliases.FirstOrDefault(a => a.Id.Equals(aliasId));
        if (alias is null)
            return TeamDomainErrors.AliasNotFound(aliasId);

        if (alias.IsPrimary) return Result.Success;

        if (alias.NormalizedValue != NameNormalization.Normalize(CurrentFullName))
            return TeamDomainErrors.AliasMismatchesCurrentIdentity;

        var demoted = _aliases.SingleOrDefault(a => a.IsPrimary);
        if (demoted is null) return TeamDomainErrors.PrimaryAliasInvariantViolated;
        demoted.Demote();

        alias.Promote();
        Raise(new TeamAliasPromoted(Id, aliasId, demoted.Id, (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return Result.Success;
    }

    /// <summary>
    /// Returns the identity period in effect on <paramref name="date"/>, or <c>null</c>
    /// if the date precedes the franchise's founding period. Never throws.
    /// </summary>
    public TeamIdentityPeriod? GetIdentityOn(DateOnly date) =>
        _identityHistory.FirstOrDefault(p => p.Contains(date));

    #endregion

    #region Helpers

    private void ValidateInvariants()
    {
        if (_identityHistory.Count == 0)
            throw new DomainException("Team must have at least one identity period.");
        if (_identityHistory.Count(p => p.IsOpen) != 1)
            throw new DomainException("Team must have exactly one open identity period.");

        // Contiguity & ordering: each closed period's EffectiveTo must equal the next period's EffectiveFrom.
        for (var i = 0; i < _identityHistory.Count - 1; i++)
        {
            var current = _identityHistory[i];
            var next = _identityHistory[i + 1];
            if (current.EffectiveTo is null)
                throw new DomainException("Only the final identity period may be open.");
            if (current.EffectiveTo != next.EffectiveFrom)
                throw new DomainException("Identity periods must be contiguous and non-overlapping.");
        }

        if (_aliases.Count == 0)
            throw new DomainException("Team must have at least one alias.");
        if (_aliases.Count(a => a.IsPrimary) != 1)
            throw new DomainException("Team must have exactly one primary alias.");

        var primary = _aliases.Single(a => a.IsPrimary);
        var expectedNormalized = NameNormalization.Normalize(CurrentFullName);
        if (primary.NormalizedValue != expectedNormalized)
            throw new DomainException(
                $"Primary alias normalized value '{primary.NormalizedValue}' does not match " +
                $"the normalized current full name '{expectedNormalized}'.");

        EnsureUniqueAliasNormalizedValues();
        EnsureNoDuplicateExternalIds(_externalIds);
    }

    private void EnsureUniqueAliasNormalizedValues()
    {
        var duplicate = _aliases
            .GroupBy(a => a.NormalizedValue)
            .FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            throw new DomainException($"Team has duplicate alias '{duplicate.Key}'.");
    }

    private static void EnsureNoDuplicateExternalIds(IReadOnlyCollection<TeamExternalId> ids)
    {
        var duplicateSource = ids
            .GroupBy(e => e.Source)
            .FirstOrDefault(g => g.Count() > 1);
        if (duplicateSource is not null)
            throw new DomainException(
                $"Team has multiple external ids from source {duplicateSource.Key}; only one is allowed per source.");
    }

    #endregion
}
