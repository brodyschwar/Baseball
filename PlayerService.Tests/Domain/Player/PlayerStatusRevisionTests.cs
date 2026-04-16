using Microsoft.Extensions.Time.Testing;
using PlayerService.Domain;
using PlayerService.Domain.Enums;
using PlayerService.Domain.Events;
using PlayerService.Domain.Player;
using PlayerService.Domain.ValueObjects;
using DomainPlayer = PlayerService.Domain.Player.Player;

namespace PlayerServiceTests.Domain.Player;

/// <summary>
/// Tests for <see cref="Player.InsertStatusPeriod"/> and
/// <see cref="Player.RemoveStatusPeriod"/>.
///
/// These two methods allow retrospective revision of a player's status history.
/// The underlying invariants (contiguous, non-overlapping, exactly one open period)
/// must hold after every operation.
///
/// NOTE: <c>PlayerStatusPeriodInserted</c> and <c>PlayerStatusPeriodRemoved</c> are
/// new domain event types that do not exist yet — they will be created during
/// implementation. This file will not compile until both the methods and their event
/// types are defined.
/// </summary>
[TestFixture]
public class PlayerStatusRevisionTests
{
    // Fixed clock: all "today" guards use this date.
    private static readonly FakeTimeProvider FakeTime =
        new(new DateTimeOffset(2026, 4, 16, 0, 0, 0, TimeSpan.Zero));

    private static readonly DateOnly Today = new(2026, 4, 16);

    // ── Helpers ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Creates a player born on <paramref name="dob"/> whose initial Active period
    /// starts at <paramref name="initialFrom"/>, then applies additional status
    /// transitions in chronological order.
    /// </summary>
    private static DomainPlayer BuildPlayer(
        DateOnly dob,
        DateOnly initialFrom,
        params (PlayerStatus status, DateOnly from)[] transitions)
    {
        var player = PlayerService.Domain.Player.Player.Register(
            new FullName("Test", "Player"),
            dob,
            new BirthCity("City", "Country"),
            BattingHandedness.Right,
            ThrowingHandedness.Right,
            statusEffectiveFrom: initialFrom,
            timeProvider: FakeTime).Value;

        foreach (var (status, from) in transitions)
            player.ChangeStatus(status, from, FakeTime);

        player.ClearDomainEvents();
        return player;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // InsertStatusPeriod
    // ═══════════════════════════════════════════════════════════════════════

    #region Standard bounded insert

    [Test]
    public void TestInsertStatusPeriod_WhenInsertedIntoMiddleOfOpenPeriod_SplitsIntoThreePeriods()
    {
        // Before: Active [2020-01-01, ∞)
        // Insert: Inactive [2022-06-01, 2024-01-01)
        // After:  Active [2020-01-01, 2022-06-01) | Inactive [2022-06-01, 2024-01-01) | Active [2024-01-01, ∞)
        var player = BuildPlayer(new DateOnly(1990, 1, 1), new DateOnly(2020, 1, 1));

        var result = player.InsertStatusPeriod(
            PlayerStatus.Inactive,
            new DateOnly(2022, 6, 1),
            new DateOnly(2024, 1, 1),
            FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.StatusHistory, Has.Exactly(3).Items);

        var periods = player.StatusHistory.OrderBy(p => p.EffectiveFrom).ToList();
        Assert.That(periods[0].Status, Is.EqualTo(PlayerStatus.Active));
        Assert.That(periods[0].EffectiveFrom, Is.EqualTo(new DateOnly(2020, 1, 1)));
        Assert.That(periods[0].EffectiveTo, Is.EqualTo(new DateOnly(2022, 6, 1)));

        Assert.That(periods[1].Status, Is.EqualTo(PlayerStatus.Inactive));
        Assert.That(periods[1].EffectiveFrom, Is.EqualTo(new DateOnly(2022, 6, 1)));
        Assert.That(periods[1].EffectiveTo, Is.EqualTo(new DateOnly(2024, 1, 1)));

        Assert.That(periods[2].Status, Is.EqualTo(PlayerStatus.Active));
        Assert.That(periods[2].EffectiveFrom, Is.EqualTo(new DateOnly(2024, 1, 1)));
        Assert.That(periods[2].IsOpen, Is.True);
    }

    [Test]
    public void TestInsertStatusPeriod_WhenInsertedAtExactBoundaryBetweenTwoPeriods_InsertsCleanly()
    {
        // Before: Active [2018-01-01, 2020-01-01) | Retired [2020-01-01, ∞)
        // Insert: Inactive [2020-01-01, 2021-01-01)
        // After:  Active [2018-01-01, 2020-01-01) | Inactive [2020-01-01, 2021-01-01) | Retired [2021-01-01, ∞)
        var player = BuildPlayer(
            new DateOnly(1990, 1, 1),
            new DateOnly(2018, 1, 1),
            (PlayerStatus.Retired, new DateOnly(2020, 1, 1)));

        var result = player.InsertStatusPeriod(
            PlayerStatus.Inactive,
            new DateOnly(2020, 1, 1),
            new DateOnly(2021, 1, 1),
            FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.StatusHistory, Has.Exactly(3).Items);

        var periods = player.StatusHistory.OrderBy(p => p.EffectiveFrom).ToList();
        Assert.That(periods[0].Status, Is.EqualTo(PlayerStatus.Active));
        Assert.That(periods[0].EffectiveTo, Is.EqualTo(new DateOnly(2020, 1, 1)));

        Assert.That(periods[1].Status, Is.EqualTo(PlayerStatus.Inactive));
        Assert.That(periods[1].EffectiveFrom, Is.EqualTo(new DateOnly(2020, 1, 1)));
        Assert.That(periods[1].EffectiveTo, Is.EqualTo(new DateOnly(2021, 1, 1)));

        Assert.That(periods[2].Status, Is.EqualTo(PlayerStatus.Retired));
        Assert.That(periods[2].EffectiveFrom, Is.EqualTo(new DateOnly(2021, 1, 1)));
        Assert.That(periods[2].IsOpen, Is.True);
    }

    [Test]
    public void TestInsertStatusPeriod_WhenInsertCoversMultiplePeriods_RemovesCoveredAndReboundsTail()
    {
        // Before: Active [2018-01-01, 2020-01-01) | Inactive [2020-01-01, 2021-01-01) | Active [2021-01-01, ∞)
        // Insert: Retired [2019-06-01, 2021-06-01)  — spans the boundary between Active and Inactive
        // After:  Active [2018-01-01, 2019-06-01) | Retired [2019-06-01, 2021-06-01) | Active [2021-06-01, ∞)
        var player = BuildPlayer(
            new DateOnly(1990, 1, 1),
            new DateOnly(2018, 1, 1),
            (PlayerStatus.Inactive, new DateOnly(2020, 1, 1)),
            (PlayerStatus.Active, new DateOnly(2021, 1, 1)));

        var result = player.InsertStatusPeriod(
            PlayerStatus.Retired,
            new DateOnly(2019, 6, 1),
            new DateOnly(2021, 6, 1),
            FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.StatusHistory, Has.Exactly(3).Items);

        var periods = player.StatusHistory.OrderBy(p => p.EffectiveFrom).ToList();
        Assert.That(periods[0].Status, Is.EqualTo(PlayerStatus.Active));
        Assert.That(periods[0].EffectiveTo, Is.EqualTo(new DateOnly(2019, 6, 1)));

        Assert.That(periods[1].Status, Is.EqualTo(PlayerStatus.Retired));
        Assert.That(periods[1].EffectiveFrom, Is.EqualTo(new DateOnly(2019, 6, 1)));
        Assert.That(periods[1].EffectiveTo, Is.EqualTo(new DateOnly(2021, 6, 1)));

        Assert.That(periods[2].Status, Is.EqualTo(PlayerStatus.Active));
        Assert.That(periods[2].EffectiveFrom, Is.EqualTo(new DateOnly(2021, 6, 1)));
        Assert.That(periods[2].IsOpen, Is.True);
    }

    #endregion

    #region Tail insert (effectiveTo = null)

    [Test]
    public void TestInsertStatusPeriod_WhenTailInsert_ClosesContainingPeriodAndReplacesTail()
    {
        // Before: Active [2018-01-01, 2020-01-01) | Inactive [2020-01-01, ∞)
        // Insert: Retired [2019-06-01, null)
        // After:  Active [2018-01-01, 2019-06-01) | Retired [2019-06-01, ∞)
        var player = BuildPlayer(
            new DateOnly(1990, 1, 1),
            new DateOnly(2018, 1, 1),
            (PlayerStatus.Inactive, new DateOnly(2020, 1, 1)));

        var result = player.InsertStatusPeriod(
            PlayerStatus.Retired,
            new DateOnly(2019, 6, 1),
            effectiveTo: null,
            FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.StatusHistory, Has.Exactly(2).Items);

        var periods = player.StatusHistory.OrderBy(p => p.EffectiveFrom).ToList();
        Assert.That(periods[0].Status, Is.EqualTo(PlayerStatus.Active));
        Assert.That(periods[0].EffectiveTo, Is.EqualTo(new DateOnly(2019, 6, 1)));

        Assert.That(periods[1].Status, Is.EqualTo(PlayerStatus.Retired));
        Assert.That(periods[1].EffectiveFrom, Is.EqualTo(new DateOnly(2019, 6, 1)));
        Assert.That(periods[1].IsOpen, Is.True);
    }

    [Test]
    public void TestInsertStatusPeriod_WhenTailInsertPredatesAllPeriods_ReplacesEntireHistory()
    {
        // Before: Active [2018-01-01, 2020-01-01) | Inactive [2020-01-01, ∞)
        // Insert: Retired [2000-01-01, null)  ← effectiveFrom is before the first period
        // After:  Retired [2000-01-01, ∞)
        //
        // Regression: ExecuteTailInsert called .First() which threw when no period
        // contained effectiveFrom (predates all existing periods). Fixed to FirstOrDefault.
        var player = BuildPlayer(
            new DateOnly(1990, 1, 1),
            new DateOnly(2018, 1, 1),
            (PlayerStatus.Inactive, new DateOnly(2020, 1, 1)));

        var result = player.InsertStatusPeriod(
            PlayerStatus.Retired,
            new DateOnly(2000, 1, 1),
            effectiveTo: null,
            FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.StatusHistory, Has.Exactly(1).Items);

        var period = player.StatusHistory.Single();
        Assert.That(period.Status, Is.EqualTo(PlayerStatus.Retired));
        Assert.That(period.EffectiveFrom, Is.EqualTo(new DateOnly(2000, 1, 1)));
        Assert.That(period.IsOpen, Is.True);
    }

    [Test]
    public void TestInsertStatusPeriod_WhenTailInsertSameStatusAsPreceding_MergesPrecedingIntoOpenPeriod()
    {
        // Before: Active [2018-01-01, 2020-01-01) | Inactive [2020-01-01, ∞)
        // Insert: Active [2019-01-01, null)  ← same status as preceding Active period
        // After:  Active [2018-01-01, ∞)       ← entire Active period extended, Inactive absorbed
        var player = BuildPlayer(
            new DateOnly(1990, 1, 1),
            new DateOnly(2018, 1, 1),
            (PlayerStatus.Inactive, new DateOnly(2020, 1, 1)));

        var result = player.InsertStatusPeriod(
            PlayerStatus.Active,
            new DateOnly(2019, 1, 1),
            effectiveTo: null,
            FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.StatusHistory, Has.Exactly(1).Items);

        var period = player.StatusHistory.Single();
        Assert.That(period.Status, Is.EqualTo(PlayerStatus.Active));
        Assert.That(period.EffectiveFrom, Is.EqualTo(new DateOnly(2018, 1, 1)));
        Assert.That(period.IsOpen, Is.True);
    }

    #endregion

    #region Same-status merge (extend preceding period)

    [Test]
    public void TestInsertStatusPeriod_WhenSameStatusAsPrecedingPeriod_ExtendsPrecedingAndTrimsContaining()
    {
        // This is the canonical "fat-finger correction" scenario from the design doc.
        //
        // Before: Active [2020-01-01, 2021-01-01) | Inactive [2021-01-01, ∞)
        // Insert: Active [2021-12-30, 2022-01-01)  ← from is within Inactive; status matches preceding Active
        // After:  Active [2020-01-01, 2022-01-01) | Inactive [2022-01-01, ∞)
        //
        // The Inactive portion [2021-01-01, 2021-12-30) is absorbed into the extended Active period.
        var player = BuildPlayer(
            new DateOnly(1990, 1, 1),
            new DateOnly(2020, 1, 1),
            (PlayerStatus.Inactive, new DateOnly(2021, 1, 1)));

        var result = player.InsertStatusPeriod(
            PlayerStatus.Active,
            new DateOnly(2021, 12, 30),
            new DateOnly(2022, 1, 1),
            FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.StatusHistory, Has.Exactly(2).Items);

        var periods = player.StatusHistory.OrderBy(p => p.EffectiveFrom).ToList();
        Assert.That(periods[0].Status, Is.EqualTo(PlayerStatus.Active));
        Assert.That(periods[0].EffectiveFrom, Is.EqualTo(new DateOnly(2020, 1, 1)));
        Assert.That(periods[0].EffectiveTo, Is.EqualTo(new DateOnly(2022, 1, 1)));

        Assert.That(periods[1].Status, Is.EqualTo(PlayerStatus.Inactive));
        Assert.That(periods[1].EffectiveFrom, Is.EqualTo(new DateOnly(2022, 1, 1)));
        Assert.That(periods[1].IsOpen, Is.True);
    }

    [Test]
    public void TestInsertStatusPeriod_WhenSameStatusAsPrecedingAndToAtBoundary_ExtendsPrecedingWithoutCreatingFragment()
    {
        // Before: Active [2018-01-01, 2020-01-01) | Inactive [2020-01-01, 2022-01-01) | Retired [2022-01-01, ∞)
        // Insert: Active [2021-06-01, 2022-01-01)  ← from within Inactive; to exactly at Retired boundary
        // After:  Active [2018-01-01, 2022-01-01) | Retired [2022-01-01, ∞)
        var player = BuildPlayer(
            new DateOnly(1990, 1, 1),
            new DateOnly(2018, 1, 1),
            (PlayerStatus.Inactive, new DateOnly(2020, 1, 1)),
            (PlayerStatus.Retired, new DateOnly(2022, 1, 1)));

        var result = player.InsertStatusPeriod(
            PlayerStatus.Active,
            new DateOnly(2021, 6, 1),
            new DateOnly(2022, 1, 1),
            FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.StatusHistory, Has.Exactly(2).Items);

        var periods = player.StatusHistory.OrderBy(p => p.EffectiveFrom).ToList();
        Assert.That(periods[0].Status, Is.EqualTo(PlayerStatus.Active));
        Assert.That(periods[0].EffectiveFrom, Is.EqualTo(new DateOnly(2018, 1, 1)));
        Assert.That(periods[0].EffectiveTo, Is.EqualTo(new DateOnly(2022, 1, 1)));

        Assert.That(periods[1].Status, Is.EqualTo(PlayerStatus.Retired));
        Assert.That(periods[1].EffectiveFrom, Is.EqualTo(new DateOnly(2022, 1, 1)));
        Assert.That(periods[1].IsOpen, Is.True);
    }

    [Test]
    public void TestInsertStatusPeriod_WhenInsertedWithinSameStatusPeriod_CompactsToUnchangedTimeline()
    {
        // Inserting a status that matches the containing period is a logical no-op — the
        // compaction step merges the split fragments back together.
        //
        // Before: Active [2020-01-01, 2022-01-01) | Inactive [2022-01-01, ∞)
        // Insert: Active [2020-06-01, 2021-06-01)  ← within Active, same status
        // After:  Active [2020-01-01, 2022-01-01) | Inactive [2022-01-01, ∞)   (unchanged)
        var player = BuildPlayer(
            new DateOnly(1990, 1, 1),
            new DateOnly(2020, 1, 1),
            (PlayerStatus.Inactive, new DateOnly(2022, 1, 1)));

        var result = player.InsertStatusPeriod(
            PlayerStatus.Active,
            new DateOnly(2020, 6, 1),
            new DateOnly(2021, 6, 1),
            FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.StatusHistory, Has.Exactly(2).Items);

        var periods = player.StatusHistory.OrderBy(p => p.EffectiveFrom).ToList();
        Assert.That(periods[0].Status, Is.EqualTo(PlayerStatus.Active));
        Assert.That(periods[0].EffectiveFrom, Is.EqualTo(new DateOnly(2020, 1, 1)));
        Assert.That(periods[0].EffectiveTo, Is.EqualTo(new DateOnly(2022, 1, 1)));

        Assert.That(periods[1].Status, Is.EqualTo(PlayerStatus.Inactive));
        Assert.That(periods[1].EffectiveFrom, Is.EqualTo(new DateOnly(2022, 1, 1)));
        Assert.That(periods[1].IsOpen, Is.True);
    }

    [Test]
    public void TestInsertStatusPeriod_WhenToLandsAtStartOfSameStatusPeriod_CompactsWithFollowingPeriod()
    {
        // When the inserted period's `to` exactly coincides with the start of a following
        // period that has the same status, the compact step merges them into one period.
        //
        // Before: Active [2018-01-01, 2018-01-02) | Retired [2018-01-02, 2020-01-01)
        //         | Inactive [2020-01-01, 2022-01-01) | Active [2022-01-01, ∞)
        // Insert: Active [2021-06-01, 2022-01-01)
        //         → P_preceding = Retired (≠ Active), so standard split applies.
        //         → `to` = 2022-01-01 = start of the following Active period.
        //         → compact merges inserted Active with the following Active.
        // After:  Active [2018-01-01, 2018-01-02) | Retired [2018-01-02, 2020-01-01)
        //         | Inactive [2020-01-01, 2021-06-01) | Active [2021-06-01, ∞)
        var player = BuildPlayer(
            new DateOnly(1990, 1, 1),
            new DateOnly(2018, 1, 1),
            (PlayerStatus.Retired, new DateOnly(2018, 1, 2)),
            (PlayerStatus.Inactive, new DateOnly(2020, 1, 1)),
            (PlayerStatus.Active, new DateOnly(2022, 1, 1)));

        var result = player.InsertStatusPeriod(
            PlayerStatus.Active,
            new DateOnly(2021, 6, 1),
            new DateOnly(2022, 1, 1),
            FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.StatusHistory, Has.Exactly(4).Items);

        var periods = player.StatusHistory.OrderBy(p => p.EffectiveFrom).ToList();
        Assert.That(periods[2].Status, Is.EqualTo(PlayerStatus.Inactive));
        Assert.That(periods[2].EffectiveTo, Is.EqualTo(new DateOnly(2021, 6, 1)));

        Assert.That(periods[3].Status, Is.EqualTo(PlayerStatus.Active));
        Assert.That(periods[3].EffectiveFrom, Is.EqualTo(new DateOnly(2021, 6, 1)));
        Assert.That(periods[3].IsOpen, Is.True);
    }

    #endregion

    #region Domain events

    [Test]
    public void TestInsertStatusPeriod_WhenSuccessful_RaisesPlayerStatusPeriodInsertedEvent()
    {
        var player = BuildPlayer(new DateOnly(1990, 1, 1), new DateOnly(2020, 1, 1));

        player.InsertStatusPeriod(
            PlayerStatus.Inactive,
            new DateOnly(2022, 1, 1),
            new DateOnly(2023, 1, 1),
            FakeTime);

        Assert.That(player.DomainEvents, Has.Exactly(1).InstanceOf<PlayerStatusPeriodInserted>());
    }

    [Test]
    public void TestInsertStatusPeriod_WhenResultingTimelineIsUnchanged_DoesNotRaiseEvent()
    {
        // Inserting same-status within same-status period produces an unchanged timeline.
        var player = BuildPlayer(new DateOnly(1990, 1, 1), new DateOnly(2020, 1, 1));

        player.InsertStatusPeriod(
            PlayerStatus.Active,
            new DateOnly(2021, 1, 1),
            new DateOnly(2022, 1, 1),
            FakeTime);

        Assert.That(player.DomainEvents, Is.Empty);
    }

    #endregion

    #region Validation errors

    [Test]
    public void TestInsertStatusPeriod_WhenFromBeforeDateOfBirth_ReturnsValidationError()
    {
        var dob = new DateOnly(1990, 6, 1);
        var player = BuildPlayer(dob, new DateOnly(2010, 1, 1));

        var result = player.InsertStatusPeriod(
            PlayerStatus.Inactive,
            dob.AddDays(-1),
            new DateOnly(2011, 1, 1),
            FakeTime);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Player.StatusBeforeBirth"));
    }

    [Test]
    public void TestInsertStatusPeriod_WhenFromInFuture_ReturnsValidationError()
    {
        var player = BuildPlayer(new DateOnly(1990, 1, 1), new DateOnly(2020, 1, 1));

        var result = player.InsertStatusPeriod(
            PlayerStatus.Inactive,
            Today.AddDays(1),
            Today.AddDays(30),
            FakeTime);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Player.StatusEffectiveInFuture"));
    }

    [Test]
    public void TestInsertStatusPeriod_WhenToInFuture_ReturnsValidationError()
    {
        var player = BuildPlayer(new DateOnly(1990, 1, 1), new DateOnly(2020, 1, 1));

        var result = player.InsertStatusPeriod(
            PlayerStatus.Inactive,
            new DateOnly(2022, 1, 1),
            Today.AddDays(1),
            FakeTime);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Player.StatusEffectiveInFuture"));
    }

    [Test]
    public void TestInsertStatusPeriod_WhenToBeforeFrom_ReturnsValidationError()
    {
        var player = BuildPlayer(new DateOnly(1990, 1, 1), new DateOnly(2020, 1, 1));

        var result = player.InsertStatusPeriod(
            PlayerStatus.Inactive,
            new DateOnly(2022, 6, 1),
            new DateOnly(2022, 1, 1),
            FakeTime);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorOr.ErrorType.Validation));
    }

    [Test]
    public void TestInsertStatusPeriod_WhenInsertingIntoOrAfterDeceasedPeriod_ReturnsValidationError()
    {
        // Deceased is a terminal status; no revision can insert a period that overlaps
        // or follows it.
        var player = BuildPlayer(
            new DateOnly(1903, 1, 1),
            new DateOnly(1920, 1, 1),
            (PlayerStatus.Deceased, new DateOnly(1941, 6, 2)));

        // Insert starting within the Deceased period.
        var result = player.InsertStatusPeriod(
            PlayerStatus.Active,
            new DateOnly(1941, 6, 3),
            new DateOnly(1942, 1, 1),
            FakeTime);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Player.InvalidStatusTransition"));
    }

    #endregion

    #region Invariants preserved

    [Test]
    public void TestInsertStatusPeriod_WhenSuccessful_PeriodsRemainsContiguousAndNonOverlapping()
    {
        // Multi-period player; bounded insert. Walk the periods afterward and assert
        // that each closed period's EffectiveTo equals the next period's EffectiveFrom.
        var player = BuildPlayer(
            new DateOnly(1990, 1, 1),
            new DateOnly(2018, 1, 1),
            (PlayerStatus.Inactive, new DateOnly(2020, 1, 1)),
            (PlayerStatus.Active, new DateOnly(2022, 1, 1)));

        player.InsertStatusPeriod(
            PlayerStatus.Retired,
            new DateOnly(2019, 6, 1),
            new DateOnly(2021, 6, 1),
            FakeTime);

        var ordered = player.StatusHistory.OrderBy(p => p.EffectiveFrom).ToList();
        Assert.That(ordered.Count(p => p.IsOpen), Is.EqualTo(1),
            "Exactly one open period must remain.");
        for (var i = 0; i < ordered.Count - 1; i++)
            Assert.That(ordered[i].EffectiveTo, Is.EqualTo(ordered[i + 1].EffectiveFrom),
                $"Period {i} must be contiguous with period {i + 1}.");
    }

    #endregion

    // ═══════════════════════════════════════════════════════════════════════
    // RemoveStatusPeriod
    // ═══════════════════════════════════════════════════════════════════════

    #region Successful removal

    [Test]
    public void TestRemoveStatusPeriod_WhenMiddlePeriodWithSameStatusNeighbors_MergesNeighbors()
    {
        // Before: Active [2018-01-01, 2020-01-01) | Inactive [2020-01-01, 2022-01-01) | Active [2022-01-01, ∞)
        // Remove: Inactive
        // After:  Active [2018-01-01, ∞)
        var player = BuildPlayer(
            new DateOnly(1990, 1, 1),
            new DateOnly(2018, 1, 1),
            (PlayerStatus.Inactive, new DateOnly(2020, 1, 1)),
            (PlayerStatus.Active, new DateOnly(2022, 1, 1)));

        var inactivePeriod = player.StatusHistory
            .Single(p => p.Status == PlayerStatus.Inactive);

        var result = player.RemoveStatusPeriod(inactivePeriod.Id, FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.StatusHistory, Has.Exactly(1).Items);

        var single = player.StatusHistory.Single();
        Assert.That(single.Status, Is.EqualTo(PlayerStatus.Active));
        Assert.That(single.EffectiveFrom, Is.EqualTo(new DateOnly(2018, 1, 1)));
        Assert.That(single.IsOpen, Is.True);
    }

    [Test]
    public void TestRemoveStatusPeriod_WhenMiddlePeriodRemoved_RaisesEventWithNullEffectiveTo()
    {
        // After merging Active + Active, the merged period is open (EffectiveTo = null).
        var player = BuildPlayer(
            new DateOnly(1990, 1, 1),
            new DateOnly(2018, 1, 1),
            (PlayerStatus.Inactive, new DateOnly(2020, 1, 1)),
            (PlayerStatus.Active, new DateOnly(2022, 1, 1)));

        var inactivePeriod = player.StatusHistory
            .Single(p => p.Status == PlayerStatus.Inactive);

        player.RemoveStatusPeriod(inactivePeriod.Id, FakeTime);

        var evt = player.DomainEvents
            .OfType<PlayerStatusPeriodRemoved>()
            .Single();

        Assert.That(evt.AbsorbingEffectiveTo, Is.Null,
            "The absorbing period is open after the merge; EffectiveTo must be null.");
    }

    [Test]
    public void TestRemoveStatusPeriod_WhenFirstPeriodRemoved_FollowingPeriodAbsorbsItsRange()
    {
        // Before: Active [2018-01-01, 2020-01-01) | Inactive [2020-01-01, ∞)
        // Remove: Active (first period — no preceding)
        // After:  Inactive [2018-01-01, ∞)
        var player = BuildPlayer(
            new DateOnly(1990, 1, 1),
            new DateOnly(2018, 1, 1),
            (PlayerStatus.Inactive, new DateOnly(2020, 1, 1)));

        var activePeriod = player.StatusHistory
            .Single(p => p.Status == PlayerStatus.Active);

        var result = player.RemoveStatusPeriod(activePeriod.Id, FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.StatusHistory, Has.Exactly(1).Items);

        var single = player.StatusHistory.Single();
        Assert.That(single.Status, Is.EqualTo(PlayerStatus.Inactive));
        Assert.That(single.EffectiveFrom, Is.EqualTo(new DateOnly(2018, 1, 1)));
        Assert.That(single.IsOpen, Is.True);
    }

    [Test]
    public void TestRemoveStatusPeriod_WhenFirstPeriodRemovedAndFollowingIsClosed_FollowingAbsorbsRange()
    {
        // Before: Active [2018-01-01, 2020-01-01) | Inactive [2020-01-01, 2022-01-01) | Active [2022-01-01, ∞)
        // Remove: Active [2018-01-01, 2020-01-01) (first period)
        // After:  Inactive [2018-01-01, 2022-01-01) | Active [2022-01-01, ∞)
        var player = BuildPlayer(
            new DateOnly(1990, 1, 1),
            new DateOnly(2018, 1, 1),
            (PlayerStatus.Inactive, new DateOnly(2020, 1, 1)),
            (PlayerStatus.Active, new DateOnly(2022, 1, 1)));

        // The first period is Active [2018-01-01, 2020-01-01).
        var firstPeriod = player.StatusHistory.OrderBy(p => p.EffectiveFrom).First();

        var result = player.RemoveStatusPeriod(firstPeriod.Id, FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(player.StatusHistory, Has.Exactly(2).Items);

        var periods = player.StatusHistory.OrderBy(p => p.EffectiveFrom).ToList();
        Assert.That(periods[0].Status, Is.EqualTo(PlayerStatus.Inactive));
        Assert.That(periods[0].EffectiveFrom, Is.EqualTo(new DateOnly(2018, 1, 1)));
        Assert.That(periods[0].EffectiveTo, Is.EqualTo(new DateOnly(2022, 1, 1)));

        var evt = player.DomainEvents
            .OfType<PlayerStatusPeriodRemoved>()
            .Single();
        Assert.That(evt.AbsorbingEffectiveTo, Is.EqualTo(new DateOnly(2022, 1, 1)),
            "Absorbing period is closed; EffectiveTo must be its close date.");
    }

    [Test]
    public void TestRemoveStatusPeriod_WhenSuccessful_RaisesPlayerStatusPeriodRemovedEvent()
    {
        var player = BuildPlayer(
            new DateOnly(1990, 1, 1),
            new DateOnly(2018, 1, 1),
            (PlayerStatus.Inactive, new DateOnly(2020, 1, 1)),
            (PlayerStatus.Active, new DateOnly(2022, 1, 1)));

        var inactivePeriod = player.StatusHistory
            .Single(p => p.Status == PlayerStatus.Inactive);

        player.RemoveStatusPeriod(inactivePeriod.Id, FakeTime);

        Assert.That(player.DomainEvents, Has.Exactly(1).InstanceOf<PlayerStatusPeriodRemoved>());
    }

    #endregion

    #region Removal errors and domain exceptions

    [Test]
    public void TestRemoveStatusPeriod_WhenMiddlePeriodHasDifferentStatusNeighbors_ThrowsDomainException()
    {
        // Before: Active [2018-01-01, 2020-01-01) | Inactive [2020-01-01, 2022-01-01) | Retired [2022-01-01, ∞)
        // Remove: Inactive — neighbors are Active and Retired (different statuses)
        var player = BuildPlayer(
            new DateOnly(1990, 1, 1),
            new DateOnly(2018, 1, 1),
            (PlayerStatus.Inactive, new DateOnly(2020, 1, 1)),
            (PlayerStatus.Retired, new DateOnly(2022, 1, 1)));

        var inactivePeriod = player.StatusHistory
            .Single(p => p.Status == PlayerStatus.Inactive);

        Assert.Throws<DomainException>(() => player.RemoveStatusPeriod(inactivePeriod.Id, FakeTime));
    }

    [Test]
    public void TestRemoveStatusPeriod_WhenRemovingOpenPeriod_ReturnsError()
    {
        var player = BuildPlayer(
            new DateOnly(1990, 1, 1),
            new DateOnly(2018, 1, 1),
            (PlayerStatus.Inactive, new DateOnly(2020, 1, 1)));

        var openPeriod = player.StatusHistory.Single(p => p.IsOpen);

        var result = player.RemoveStatusPeriod(openPeriod.Id, FakeTime);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Player.CannotRemoveOpenStatusPeriod"));
    }

    [Test]
    public void TestRemoveStatusPeriod_WhenOnlyOnePeriodExists_ReturnsError()
    {
        var player = BuildPlayer(new DateOnly(1990, 1, 1), new DateOnly(2020, 1, 1));

        var onlyPeriod = player.StatusHistory.Single();

        var result = player.RemoveStatusPeriod(onlyPeriod.Id, FakeTime);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Player.CannotRemoveOnlyStatusPeriod"));
    }

    [Test]
    public void TestRemoveStatusPeriod_WhenPeriodNotFound_ReturnsNotFoundError()
    {
        var player = BuildPlayer(new DateOnly(1990, 1, 1), new DateOnly(2020, 1, 1));

        var result = player.RemoveStatusPeriod(PlayerStatusPeriodId.New(), FakeTime);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorOr.ErrorType.NotFound));
    }

    #endregion

    #region Invariants preserved after removal

    [Test]
    public void TestRemoveStatusPeriod_WhenSuccessful_PeriodsRemainsContiguousWithSingleOpenPeriod()
    {
        var player = BuildPlayer(
            new DateOnly(1990, 1, 1),
            new DateOnly(2018, 1, 1),
            (PlayerStatus.Inactive, new DateOnly(2020, 1, 1)),
            (PlayerStatus.Active, new DateOnly(2022, 1, 1)));

        var inactivePeriod = player.StatusHistory
            .Single(p => p.Status == PlayerStatus.Inactive);

        player.RemoveStatusPeriod(inactivePeriod.Id, FakeTime);

        var ordered = player.StatusHistory.OrderBy(p => p.EffectiveFrom).ToList();
        Assert.That(ordered.Count(p => p.IsOpen), Is.EqualTo(1),
            "Exactly one open period must remain.");
        for (var i = 0; i < ordered.Count - 1; i++)
            Assert.That(ordered[i].EffectiveTo, Is.EqualTo(ordered[i + 1].EffectiveFrom),
                $"Period {i} must be contiguous with period {i + 1}.");
    }

    #endregion
}
