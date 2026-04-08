using PlayerService.Domain.Enums;
using PlayerService.Domain.Events;
using PlayerService.Domain.ValueObjects;

namespace PlayerService.Domain.Player;

/// <summary>
/// Aggregate root for a baseball player. Owns identity (canonical id, external ids,
/// aliases), career-stable biographical attributes, and a temporal status history.
///
/// Constructing a <see cref="Player"/> via <see cref="Register"/> raises
/// <see cref="PlayerRegistered"/>. Rehydration from persistence must use the internal
/// constructor and call <see cref="AggregateRoot{TId}.ClearDomainEvents"/> after
/// reconstructing the aggregate.
/// </summary>
public class Player : AggregateRoot<PlayerId>
{
    #region Fields

    private readonly List<PlayerAlias> _aliases;
    private readonly List<PlayerStatusPeriod> _statusHistory;
    private readonly List<PlayerExternalId> _externalIds;

    #endregion

    #region Constructors

    /// <summary>Rehydration constructor — used by Infrastructure rehydrators only.</summary>
    public Player(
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
    /// </summary>
    public static Player Register(
        FullName name,
        DateOnly dateOfBirth,
        BirthCity birthCity,
        BattingHandedness battingHandedness,
        ThrowingHandedness throwingHandedness,
        int? heightInches = null,
        DateOnly? debutDate = null,
        DateOnly? statusEffectiveFrom = null,
        IEnumerable<PlayerExternalId>? externalIds = null)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        if (dateOfBirth >= today)
            throw new DomainException("Player date of birth must be in the past.");

        if (debutDate is { } debut && debut < dateOfBirth)
            throw new DomainException("Player debut date cannot be before date of birth.");

        if (heightInches is { } h && (h <= 0 || h > 120))
            throw new DomainException("Player height must be between 1 and 120 inches.");

        var statusStart = statusEffectiveFrom ?? today;
        if (statusStart < dateOfBirth)
            throw new DomainException("Player status cannot begin before date of birth.");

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
            DateTimeOffset.UtcNow));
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

    private PlayerStatusPeriod CurrentPeriod =>
        _statusHistory.SingleOrDefault(p => p.IsOpen)
        ?? throw new DomainException("Player has no open status period — aggregate is in an invalid state.");

    #endregion

    #region Behaviour Methods

    /// <summary>
    /// Updates career-stable core attributes. Renaming the player rewrites the primary
    /// alias to match the new name. Pass <c>null</c> to leave a field unchanged.
    /// </summary>
    public void UpdateCoreAttributes(
        FullName? newName = null,
        BirthCity? newBirthCity = null,
        int? newHeightInches = null,
        DateOnly? newDebutDate = null,
        BattingHandedness? newBattingHandedness = null,
        ThrowingHandedness? newThrowingHandedness = null)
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
                throw new DomainException("Player height must be between 1 and 120 inches.");
            if (h != HeightInches)
            {
                HeightInches = h;
                changed = true;
            }
        }

        if (newDebutDate is { } debut)
        {
            if (debut < DateOfBirth)
                throw new DomainException("Player debut date cannot be before date of birth.");
            if (debut != DebutDate)
            {
                DebutDate = debut;
                changed = true;
            }
        }

        if (newBattingHandedness is { } bh && bh != BattingHandedness)
        {
            BattingHandedness = bh;
            changed = true;
        }

        if (newThrowingHandedness is { } th && th != ThrowingHandedness)
        {
            ThrowingHandedness = th;
            changed = true;
        }

        if (changed)
            Raise(new PlayerCoreAttributesUpdated(
                Id, Name, HeightInches, DebutDate, BirthCity, DateTimeOffset.UtcNow));
    }

    /// <summary>
    /// Assigns an external identifier from a known source. Conflicts with an existing
    /// id from the same source on this player throw <see cref="DomainException"/>.
    /// Cross-player uniqueness is enforced at the Application/Infrastructure boundary.
    /// </summary>
    public void AssignExternalId(PlayerExternalId externalId)
    {
        if (_externalIds.Any(e => e.Source == externalId.Source && e.Value == externalId.Value))
            return; // idempotent

        if (_externalIds.Any(e => e.Source == externalId.Source))
            throw new DomainException(
                $"Player already has an external id from source {externalId.Source}. Remove it before assigning a new one.");

        _externalIds.Add(externalId);
        Raise(new PlayerExternalIdAssigned(Id, externalId.Source, externalId.Value, DateTimeOffset.UtcNow));
    }

    /// <summary>Removes the external id for the given source, if present. Idempotent.</summary>
    public void RemoveExternalId(PlayerExternalIdSource source)
    {
        var existing = _externalIds.FirstOrDefault(e => e.Source == source);
        if (existing is null) return;

        _externalIds.Remove(existing);
        Raise(new PlayerExternalIdRemoved(Id, existing.Source, existing.Value, DateTimeOffset.UtcNow));
    }

    /// <summary>
    /// Adds a non-primary alias. Idempotent against the normalized form: re-adding an
    /// existing alias is a no-op.
    /// </summary>
    public PlayerAliasId AddAlias(string value, string? source = null)
    {
        var alias = new PlayerAlias(PlayerAliasId.New(), value, source, isPrimary: false);

        var existing = _aliases.FirstOrDefault(a => a.NormalizedValue == alias.NormalizedValue);
        if (existing is not null)
            return existing.Id;

        _aliases.Add(alias);
        Raise(new PlayerAliasAdded(
            Id, alias.Id, alias.Value, alias.NormalizedValue, alias.Source, alias.IsPrimary, DateTimeOffset.UtcNow));
        return alias.Id;
    }

    /// <summary>Removes an alias by id. The primary alias cannot be removed.</summary>
    public void RemoveAlias(PlayerAliasId aliasId)
    {
        var alias = _aliases.FirstOrDefault(a => a.Id.Equals(aliasId));
        if (alias is null) return;

        if (alias.IsPrimary)
            throw new DomainException("Cannot remove the primary alias. Promote another alias first or rename the player.");

        _aliases.Remove(alias);
        Raise(new PlayerAliasRemoved(Id, aliasId, DateTimeOffset.UtcNow));
    }

    /// <summary>
    /// Promotes an existing alias to primary, demoting the current primary. Idempotent.
    /// </summary>
    public void PromoteAliasToPrimary(PlayerAliasId aliasId)
    {
        var alias = _aliases.FirstOrDefault(a => a.Id.Equals(aliasId))
            ?? throw new DomainException($"Alias {aliasId.Value} does not exist on this player.");

        if (alias.IsPrimary) return;

        var demoted = _aliases.Single(a => a.IsPrimary);
        demoted.Demote();

        alias.Promote();
        Raise(new PlayerAliasPromoted(Id, aliasId, demoted.Id, DateTimeOffset.UtcNow));
    }

    /// <summary>
    /// Records a status transition. Closes the currently-open period at
    /// <paramref name="effectiveFrom"/> and opens a new period with the new status.
    /// </summary>
    public void ChangeStatus(PlayerStatus newStatus, DateOnly effectiveFrom)
    {
        var current = CurrentPeriod;

        if (effectiveFrom < current.EffectiveFrom)
            throw new DomainException(
                "Status change effective date cannot be before the current status period began.");

        if (newStatus == current.Status)
            return; // idempotent — no transition

        var previousStatus = current.Status;
        current.Close(effectiveFrom);
        _statusHistory.Add(new PlayerStatusPeriod(
            PlayerStatusPeriodId.New(),
            newStatus,
            effectiveFrom,
            effectiveTo: null));

        Raise(new PlayerStatusChanged(Id, previousStatus, newStatus, effectiveFrom, DateTimeOffset.UtcNow));
    }

    /// <summary>
    /// Returns true if the player held <see cref="PlayerStatus.Active"/> on the given
    /// date. Returns false if the date is outside any recorded period.
    /// </summary>
    public bool WasActiveOn(DateOnly date)
    {
        var period = _statusHistory.FirstOrDefault(p => p.Contains(date));
        return period is not null && period.Status == PlayerStatus.Active;
    }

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
