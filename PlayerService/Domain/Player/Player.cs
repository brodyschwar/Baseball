using ErrorOr;
using PlayerService.Domain.Enums;
using PlayerService.Domain.Events;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Player;

/// <summary>
/// Aggregate root for a baseball player. Owns identity (canonical id, external ids,
/// aliases), career-stable biographical attributes, and a temporal status history.
///
/// Mutating methods and the <see cref="Register"/> factory return
/// <see cref="ErrorOr{T}"/> for expected failures (validation, conflict, not-found).
/// Constructor invariant violations still throw <see cref="DomainException"/> — those
/// are reachable only via a bug in the factory or the rehydrator, never user input.
/// </summary>
public class Player : AggregateRoot<PlayerId>
{
    #region Fields

    private readonly List<PlayerAlias> _aliases;
    private readonly List<PlayerStatusPeriod> _statusHistory;
    private readonly List<PlayerExternalId> _externalIds;

    #endregion

    #region Constructors

    /// <summary>
    /// Rehydration constructor. Private so the only paths into a <see cref="Player"/>
    /// instance are <see cref="Register"/> (new aggregates, raises events) and
    /// <see cref="Rehydrate"/> (loaded from persistence, no events). Application and
    /// Presentation code cannot construct an aggregate that bypasses the factories.
    /// </summary>
    private Player(
        PlayerId id,
        FullName name,
        DateOnly dateOfBirth,
        BirthCity birthCity,
        BattingHandedness battingHandedness,
        ThrowingHandedness throwingHandedness,
        int? heightInches,
        DateOnly? debutDate,
        IEnumerable<PlayerAlias> aliases,
        IEnumerable<PlayerStatusPeriod> statusHistory,
        IEnumerable<PlayerExternalId> externalIds)
        : base(id)
    {
        Name = name;
        DateOfBirth = dateOfBirth;
        BirthCity = birthCity;
        BattingHandedness = battingHandedness;
        ThrowingHandedness = throwingHandedness;
        HeightInches = heightInches;
        DebutDate = debutDate;

        _aliases = aliases.ToList();
        _statusHistory = statusHistory.OrderBy(p => p.EffectiveFrom).ToList();
        _externalIds = externalIds.ToList();

        ValidateInvariants();
    }

    #endregion

    #region Factory

    /// <summary>
    /// Registers a brand-new player. Validates required attributes, creates the
    /// initial <see cref="PlayerStatus.Active"/> status period, seeds the primary alias
    /// from <paramref name="name"/>, and raises <see cref="PlayerRegistered"/>.
    ///
    /// User-input validation that's also enforced by the gRPC validators is repeated
    /// here as defense-in-depth and surfaces as <see cref="ErrorType.Validation"/>.
    /// </summary>
    public static ErrorOr<Player> Register(
        FullName name,
        DateOnly dateOfBirth,
        BirthCity birthCity,
        BattingHandedness battingHandedness,
        ThrowingHandedness throwingHandedness,
        int? heightInches = null,
        DateOnly? debutDate = null,
        DateOnly? statusEffectiveFrom = null,
        IEnumerable<PlayerExternalId>? externalIds = null,
        TimeProvider? timeProvider = null)
    {
        var clock = timeProvider ?? TimeProvider.System;
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);

        if (dateOfBirth >= today)
            return PlayerDomainErrors.DateOfBirthInFuture;

        if (debutDate is { } debut && debut < dateOfBirth)
            return PlayerDomainErrors.DebutBeforeBirth;

        if (heightInches is { } h && (h <= 0 || h > 120))
            return PlayerDomainErrors.HeightOutOfRange;

        var statusStart = statusEffectiveFrom ?? today;
        if (statusStart < dateOfBirth)
            return PlayerDomainErrors.StatusBeforeBirth;
        if (statusStart > today)
            return PlayerDomainErrors.StatusEffectiveInFuture;

        var initialPeriod = new PlayerStatusPeriod(
            PlayerStatusPeriodId.New(),
            PlayerStatus.Active,
            statusStart,
            effectiveTo: null);

        var primaryAlias = new PlayerAlias(
            PlayerAliasId.New(),
            name.Display,
            source: null,
            isPrimary: true);

        var seededExternalIds = (externalIds ?? Array.Empty<PlayerExternalId>()).ToList();
        EnsureNoDuplicateExternalIds(seededExternalIds);

        var player = new Player(
            PlayerId.New(),
            name,
            dateOfBirth,
            birthCity,
            battingHandedness,
            throwingHandedness,
            heightInches,
            debutDate,
            aliases: new[] { primaryAlias },
            statusHistory: new[] { initialPeriod },
            externalIds: seededExternalIds);

        // NOTE (v1): PlayerRegistered intentionally does not include the initial status
        // period's effective-from date. Downstream consumers projecting status history
        // off events alone cannot reconstruct the initial Active period from this event
        // — they need to also consume PlayerStatusChanged or query the read side. This
        // is acceptable for v1; revisit if a consumer needs event-only history.
        player.Raise(new PlayerRegistered(
            player.Id,
            name,
            dateOfBirth,
            birthCity,
            heightInches,
            battingHandedness,
            throwingHandedness,
            debutDate,
            seededExternalIds,
            clock.GetUtcNow()));
        return player;
    }

    /// <summary>
    /// Reconstructs a <see cref="Player"/> from persisted state. Does not raise any
    /// domain events. Used by Infrastructure rehydrators; do not call from Application
    /// or Presentation code.
    /// </summary>
    public static Player Rehydrate(
        PlayerId id,
        FullName name,
        DateOnly dateOfBirth,
        BirthCity birthCity,
        BattingHandedness battingHandedness,
        ThrowingHandedness throwingHandedness,
        int? heightInches,
        DateOnly? debutDate,
        IEnumerable<PlayerAlias> aliases,
        IEnumerable<PlayerStatusPeriod> statusHistory,
        IEnumerable<PlayerExternalId> externalIds)
    {
        var player = new Player(
            id,
            name,
            dateOfBirth,
            birthCity,
            battingHandedness,
            throwingHandedness,
            heightInches,
            debutDate,
            aliases,
            statusHistory,
            externalIds);
        player.ClearDomainEvents();
        return player;
    }

    #endregion

    #region Properties

    public FullName Name { get; private set; }
    public DateOnly DateOfBirth { get; private set; }
    public BirthCity BirthCity { get; private set; }
    public BattingHandedness BattingHandedness { get; private set; }
    public ThrowingHandedness ThrowingHandedness { get; private set; }

    /// <summary>Stable adult height. Nullable until known.</summary>
    public int? HeightInches { get; private set; }

    /// <summary>MLB debut date if known.</summary>
    public DateOnly? DebutDate { get; private set; }

    public IReadOnlyList<PlayerAlias> Aliases => _aliases.AsReadOnly();
    public IReadOnlyList<PlayerStatusPeriod> StatusHistory => _statusHistory.AsReadOnly();
    public IReadOnlyList<PlayerExternalId> ExternalIds => _externalIds.AsReadOnly();

    /// <summary>The status of the currently-open <see cref="PlayerStatusPeriod"/>.</summary>
    public PlayerStatus CurrentStatus => CurrentPeriod.Status;

    private PlayerStatusPeriod CurrentPeriod => _statusHistory.Single(p => p.IsOpen);

    #endregion

    #region Behaviour Methods

    /// <summary>
    /// Updates career-stable core attributes. Renaming the player rewrites the primary
    /// alias to match the new name. Pass <c>null</c> to leave a field unchanged.
    /// </summary>
    public ErrorOr<Success> UpdateCoreAttributes(
        FullName? newName = null,
        BirthCity? newBirthCity = null,
        int? newHeightInches = null,
        DateOnly? newDebutDate = null,
        TimeProvider? timeProvider = null)
    {
        var changed = false;

        if (newName is not null && !newName.Equals(Name))
        {
            Name = newName;
            var primary = _aliases.Single(a => a.IsPrimary);
            primary.RewriteValue(newName.Display);
            EnsureUniqueAliasNormalizedValues();
            changed = true;
        }

        if (newBirthCity is not null && !newBirthCity.Equals(BirthCity))
        {
            BirthCity = newBirthCity;
            changed = true;
        }

        if (newHeightInches is { } h)
        {
            if (h <= 0 || h > 120)
                return PlayerDomainErrors.HeightOutOfRange;
            if (h != HeightInches)
            {
                HeightInches = h;
                changed = true;
            }
        }

        if (newDebutDate is { } debut)
        {
            if (debut < DateOfBirth)
                return PlayerDomainErrors.DebutBeforeBirth;
            if (debut != DebutDate)
            {
                DebutDate = debut;
                changed = true;
            }
        }

        if (changed)
            Raise(new PlayerCoreAttributesUpdated(
                Id, Name, HeightInches, DebutDate, BirthCity,
                (timeProvider ?? TimeProvider.System).GetUtcNow()));

        return Result.Success;
    }

    /// <summary>
    /// Assigns an external identifier from a known source. Idempotent against an exact
    /// match. Returns a conflict error if a different value already exists for the same
    /// source. Cross-player uniqueness is enforced at the Application/Infrastructure
    /// boundary by the unique index.
    /// </summary>
    public ErrorOr<Success> AssignExternalId(PlayerExternalId externalId, TimeProvider? timeProvider = null)
    {
        if (_externalIds.Any(e => e.Source == externalId.Source && e.Value == externalId.Value))
            return Result.Success; // idempotent

        if (_externalIds.Any(e => e.Source == externalId.Source))
            return PlayerDomainErrors.ExternalIdSourceTaken(externalId.Source);

        _externalIds.Add(externalId);
        Raise(new PlayerExternalIdAssigned(
            Id, externalId.Source, externalId.Value,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return Result.Success;
    }

    /// <summary>Removes the external id for the given source, if present. Idempotent.</summary>
    public ErrorOr<Success> RemoveExternalId(PlayerExternalIdSource source, TimeProvider? timeProvider = null)
    {
        var existing = _externalIds.FirstOrDefault(e => e.Source == source);
        if (existing is null) return Result.Success;

        _externalIds.Remove(existing);
        Raise(new PlayerExternalIdRemoved(
            Id, existing.Source, existing.Value,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return Result.Success;
    }

    /// <summary>
    /// Adds a non-primary alias. Idempotent against the normalized form: re-adding an
    /// existing alias is a no-op and returns the existing alias id.
    /// </summary>
    public ErrorOr<PlayerAliasId> AddAlias(string value, string? source = null, TimeProvider? timeProvider = null)
    {
        var alias = new PlayerAlias(PlayerAliasId.New(), value, source, isPrimary: false);

        var existing = _aliases.FirstOrDefault(a => a.NormalizedValue == alias.NormalizedValue);
        if (existing is not null)
            return existing.Id;

        _aliases.Add(alias);
        Raise(new PlayerAliasAdded(
            Id, alias.Id, alias.Value, alias.NormalizedValue, alias.Source, alias.IsPrimary,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return alias.Id;
    }

    /// <summary>Removes an alias by id. The primary alias cannot be removed.</summary>
    public ErrorOr<Success> RemoveAlias(PlayerAliasId aliasId, TimeProvider? timeProvider = null)
    {
        var alias = _aliases.FirstOrDefault(a => a.Id.Equals(aliasId));
        if (alias is null) return Result.Success;

        if (alias.IsPrimary)
            return PlayerDomainErrors.CannotRemovePrimaryAlias;

        _aliases.Remove(alias);
        Raise(new PlayerAliasRemoved(Id, aliasId, (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return Result.Success;
    }

    /// <summary>
    /// Promotes an existing alias to primary, demoting the current primary. Idempotent.
    /// </summary>
    public ErrorOr<Success> PromoteAliasToPrimary(PlayerAliasId aliasId, TimeProvider? timeProvider = null)
    {
        var alias = _aliases.FirstOrDefault(a => a.Id.Equals(aliasId));
        if (alias is null)
            return PlayerDomainErrors.AliasNotFound(aliasId);

        if (alias.IsPrimary) return Result.Success;

        var demoted = _aliases.Single(a => a.IsPrimary);
        demoted.Demote();

        alias.Promote();
        Raise(new PlayerAliasPromoted(Id, aliasId, demoted.Id, (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return Result.Success;
    }

    /// <summary>
    /// Records a status transition. Closes the currently-open period at
    /// <paramref name="effectiveFrom"/> and opens a new period with the new status.
    /// </summary>
    public ErrorOr<Success> ChangeStatus(
        PlayerStatus newStatus,
        DateOnly effectiveFrom,
        TimeProvider? timeProvider = null)
    {
        var today = DateOnly.FromDateTime((timeProvider ?? TimeProvider.System).GetUtcNow().UtcDateTime);
        var current = CurrentPeriod;

        if (current.Status == PlayerStatus.Deceased)
            return PlayerDomainErrors.InvalidStatusTransition(current.Status, newStatus);

        if (effectiveFrom > today)
            return PlayerDomainErrors.StatusEffectiveInFuture;

        if (effectiveFrom < current.EffectiveFrom)
            return PlayerDomainErrors.StatusEffectiveBeforeCurrentPeriod;

        if (newStatus == current.Status)
            return Result.Success; // idempotent — no transition

        var previousStatus = current.Status;
        current.Close(effectiveFrom);
        _statusHistory.Add(new PlayerStatusPeriod(
            PlayerStatusPeriodId.New(),
            newStatus,
            effectiveFrom,
            effectiveTo: null));

        Raise(new PlayerStatusChanged(Id, previousStatus, newStatus, effectiveFrom,
            (timeProvider ?? TimeProvider.System).GetUtcNow()));
        return Result.Success;
    }

    /// <summary>
    /// Returns the player's status on the given date, or <c>null</c> if the date is
    /// outside any recorded period. Distinguishes "no recorded period" from "recorded
    /// but not Active."
    /// </summary>
    public PlayerStatus? GetStatusOn(DateOnly date) =>
        _statusHistory.FirstOrDefault(p => p.Contains(date))?.Status;

    /// <summary>
    /// Returns true if the player held <see cref="PlayerStatus.Active"/> on the given
    /// date. Returns false both for "no recorded period" and "recorded but not Active";
    /// callers that need to distinguish should use <see cref="GetStatusOn"/>.
    /// </summary>
    public bool WasActiveOn(DateOnly date) =>
        GetStatusOn(date) == PlayerStatus.Active;

    #endregion

    #region Helpers

    private void ValidateInvariants()
    {
        if (_aliases.Count == 0)
            throw new DomainException("Player must have at least one alias.");
        if (_aliases.Count(a => a.IsPrimary) != 1)
            throw new DomainException("Player must have exactly one primary alias.");
        EnsureUniqueAliasNormalizedValues();

        if (_statusHistory.Count == 0)
            throw new DomainException("Player must have at least one status period.");
        if (_statusHistory.Count(p => p.IsOpen) != 1)
            throw new DomainException("Player must have exactly one open status period.");

        // Contiguity & ordering: each closed period's EffectiveTo must equal the next period's EffectiveFrom.
        for (var i = 0; i < _statusHistory.Count - 1; i++)
        {
            var current = _statusHistory[i];
            var next = _statusHistory[i + 1];
            if (current.EffectiveTo is null)
                throw new DomainException("Only the final status period may be open.");
            if (current.EffectiveTo != next.EffectiveFrom)
                throw new DomainException("Status periods must be contiguous and non-overlapping.");
        }

        EnsureNoDuplicateExternalIds(_externalIds);
    }

    private void EnsureUniqueAliasNormalizedValues()
    {
        var duplicate = _aliases
            .GroupBy(a => a.NormalizedValue)
            .FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            throw new DomainException($"Player has duplicate alias '{duplicate.Key}'.");
    }

    private static void EnsureNoDuplicateExternalIds(IReadOnlyCollection<PlayerExternalId> ids)
    {
        var duplicateSource = ids
            .GroupBy(e => e.Source)
            .FirstOrDefault(g => g.Count() > 1);
        if (duplicateSource is not null)
            throw new DomainException(
                $"Player has multiple external ids from source {duplicateSource.Key}; only one is allowed per source.");
    }

    #endregion
}
