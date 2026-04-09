using System.Reflection;
using Microsoft.Extensions.Time.Testing;
using TeamService.Domain.Enums;
using TeamService.Domain.Events;
using TeamService.Domain.Team;
using TeamService.Domain.ValueObjects;
using TeamServiceTests.Builders;
using DomainTeam = TeamService.Domain.Team.Team;

namespace TeamServiceTests.Domain.Team;

[TestFixture]
public class TeamTests
{
    // ── Registration ──────────────────────────────────────────────────────────

    [Test]
    public void TestRegister_WhenValid_ReturnsTeamAndRaisesEvent()
    {
        var result = DomainTeam.Register("Boston", "Red Sox", "BOS", new DateOnly(1901, 4, 26));

        Assert.That(result.IsError, Is.False);
        var team = result.Value;
        Assert.That(team.CurrentIdentity.City, Is.EqualTo("Boston"));
        Assert.That(team.CurrentIdentity.Nickname, Is.EqualTo("Red Sox"));
        Assert.That(team.CurrentIdentity.Abbreviation, Is.EqualTo("BOS"));
        Assert.That(team.CurrentIdentity.ChangeReason, Is.Null);
        Assert.That(team.IdentityHistory, Has.Exactly(1).Items);
        Assert.That(team.Aliases, Has.Exactly(1).Matches<TeamAlias>(a => a.IsPrimary && a.Value == "Boston Red Sox"));
        Assert.That(team.DomainEvents, Has.Some.InstanceOf<TeamRegistered>());
    }

    [Test]
    public void TestRegister_WhenCityIsNull_FullNameIsNicknameOnly()
    {
        var result = DomainTeam.Register(null, "Athletics", "ATH", new DateOnly(1901, 1, 1));

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.CurrentFullName, Is.EqualTo("Athletics"));
        Assert.That(result.Value.Aliases.Single(a => a.IsPrimary).Value, Is.EqualTo("Athletics"));
    }

    [Test]
    public void TestRegister_WithInitialExternalIds_StoresIds()
    {
        var extId = new TeamExternalId(TeamExternalIdSource.MlbStatsApi, "111");
        var result = DomainTeam.Register("Boston", "Red Sox", "BOS", new DateOnly(1901, 4, 26),
            initialExternalIds: [extId]);

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.ExternalIds, Contains.Item(extId));
    }

    // ── GetIdentityOn ─────────────────────────────────────────────────────────

    [Test]
    public void TestGetIdentityOn_WhenDateIsInFoundingPeriod_ReturnsFoundingIdentity()
    {
        var team = TeamBuilder.ExposToNationals();

        var identity = team.GetIdentityOn(new DateOnly(1994, 4, 4));

        Assert.That(identity, Is.Not.Null);
        Assert.That(identity!.Nickname, Is.EqualTo("Expos"));
        Assert.That(identity.City, Is.EqualTo("Montreal"));
    }

    [Test]
    public void TestGetIdentityOn_WhenDateIsInSecondPeriod_ReturnsSecondIdentity()
    {
        var team = TeamBuilder.ExposToNationals();

        var identity = team.GetIdentityOn(new DateOnly(2026, 4, 8));

        Assert.That(identity, Is.Not.Null);
        Assert.That(identity!.Nickname, Is.EqualTo("Nationals"));
        Assert.That(identity.City, Is.EqualTo("Washington"));
    }

    [Test]
    public void TestGetIdentityOn_WhenDateIsExactlyAtPeriodBoundary_ReturnsNewPeriod()
    {
        var team = TeamBuilder.ExposToNationals();
        // The boundary date (2005-04-04) closes the Expos period (exclusive) and opens the Nationals period (inclusive).
        var identity = team.GetIdentityOn(new DateOnly(2005, 4, 4));

        Assert.That(identity!.Nickname, Is.EqualTo("Nationals"));
    }

    [Test]
    public void TestGetIdentityOn_WhenDateBeforeFoundingPeriod_ReturnsNull()
    {
        var team = TeamBuilder.RedSox();

        var identity = team.GetIdentityOn(new DateOnly(1900, 1, 1));

        Assert.That(identity, Is.Null);
    }

    // ── ChangeIdentity ────────────────────────────────────────────────────────

    [Test]
    public void TestChangeIdentity_WhenValid_ClosesOldPeriodAndOpensNew()
    {
        var team = TeamBuilder.RedSox();
        team.ClearDomainEvents();

        var result = team.ChangeIdentity("Boston", "Americans", "BNA",
            new DateOnly(1901, 5, 1), IdentityChangeReason.Rebrand);

        Assert.That(result.IsError, Is.False);
        Assert.That(team.IdentityHistory, Has.Exactly(2).Items);
        Assert.That(team.CurrentIdentity.Nickname, Is.EqualTo("Americans"));
        Assert.That(team.IdentityHistory[0].EffectiveTo, Is.EqualTo(new DateOnly(1901, 5, 1)));
        Assert.That(team.DomainEvents, Has.Some.InstanceOf<TeamIdentityChanged>());
    }

    [Test]
    public void TestChangeIdentity_WhenOldNameNotInAliases_AddsOldNameAsNonPrimaryAlias()
    {
        var team = TeamBuilder.RedSox(); // "Boston Red Sox" is the primary alias

        team.ChangeIdentity("Boston", "Americans", "BNA", new DateOnly(1901, 5, 1), IdentityChangeReason.Rebrand);

        // Old name "Boston Red Sox" should now exist as a non-primary alias
        Assert.That(team.Aliases, Has.Some.Matches<TeamAlias>(
            a => a.NormalizedValue == "boston red sox" && !a.IsPrimary));
    }

    [Test]
    public void TestChangeIdentity_WhenNewNameMatchesExistingNonPrimaryAlias_RemovesCollidingAliasAndSetsNewPrimary()
    {
        // Set up: first change creates "Boston Red Sox" as non-primary, "Boston Americans" as primary.
        var team = TeamBuilder.RedSox();
        team.ChangeIdentity("Boston", "Americans", "BNA", new DateOnly(1901, 5, 1), IdentityChangeReason.Rebrand);
        // Aliases: primary "Boston Americans", non-primary "Boston Red Sox" → count 2.

        // Second change back to "Boston Red Sox". The new primary will be "Boston Red Sox" which
        // already exists as a non-primary alias. The implementation removes the colliding non-primary
        // and adds the old era's name ("Boston Americans") as non-primary instead — net count unchanged.
        team.ChangeIdentity("Boston", "Red Sox", "BOS", new DateOnly(1908, 1, 1), IdentityChangeReason.Rebrand);

        // Exactly one "Boston Red Sox" (the primary) — no duplicates.
        Assert.That(team.Aliases.Where(a => a.NormalizedValue == "boston red sox"), Has.Exactly(1).Items);
        Assert.That(team.Aliases.Single(a => a.NormalizedValue == "boston red sox").IsPrimary, Is.True);
        // "Boston Americans" is now preserved as a non-primary alias.
        Assert.That(team.Aliases, Has.Some.Matches<TeamAlias>(
            a => a.NormalizedValue == "boston americans" && !a.IsPrimary));
    }

    [Test]
    public void TestChangeIdentity_RewritesPrimaryAliasToNewFullName()
    {
        var team = TeamBuilder.RedSox();

        team.ChangeIdentity("Washington", "Nationals", "WSN",
            new DateOnly(2005, 4, 4), IdentityChangeReason.Relocation);

        var primary = team.Aliases.Single(a => a.IsPrimary);
        Assert.That(primary.Value, Is.EqualTo("Washington Nationals"));
    }

    [Test]
    public void TestChangeIdentity_WhenEffectiveFromBeforeCurrentPeriodStart_ReturnsValidationError()
    {
        var team = TeamBuilder.RedSox(); // founded 1901-04-26

        var result = team.ChangeIdentity("Boston", "Americans", "BNA",
            new DateOnly(1900, 1, 1), IdentityChangeReason.Rebrand);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Team.IdentityChangeEffectiveTooEarly"));
    }

    [Test]
    public void TestChangeIdentity_WhenFutureDated_IsAllowed()
    {
        var team = TeamBuilder.RedSox();
        var futureDate = new DateOnly(2030, 1, 1);

        var result = team.ChangeIdentity("Boston", "Sox", "BSX", futureDate, IdentityChangeReason.Rebrand);

        Assert.That(result.IsError, Is.False);
        Assert.That(team.CurrentIdentity.Nickname, Is.EqualTo("Sox"));
    }

    [Test]
    public void TestChangeIdentity_WhenEffectiveFromEqualToCurrentPeriodStart_IsAllowed()
    {
        var team = TeamBuilder.RedSox(); // founded 1901-04-26

        var result = team.ChangeIdentity("Boston", "Americans", "BNA",
            new DateOnly(1901, 4, 26), IdentityChangeReason.Rebrand);

        Assert.That(result.IsError, Is.False);
    }

    [Test]
    public void TestChangeIdentity_EventPayloadCarriesOldAndNewValues()
    {
        var team = TeamBuilder.RedSox();
        team.ClearDomainEvents();

        team.ChangeIdentity("Washington", "Nationals", "WSN",
            new DateOnly(2005, 4, 4), IdentityChangeReason.Relocation);

        var evt = team.DomainEvents.OfType<TeamIdentityChanged>().Single();
        Assert.That(evt.OldCity, Is.EqualTo("Boston"));
        Assert.That(evt.OldNickname, Is.EqualTo("Red Sox"));
        Assert.That(evt.OldAbbreviation, Is.EqualTo("BOS"));
        Assert.That(evt.NewCity, Is.EqualTo("Washington"));
        Assert.That(evt.NewNickname, Is.EqualTo("Nationals"));
        Assert.That(evt.ChangeReason, Is.EqualTo(IdentityChangeReason.Relocation));
    }

    // ── AssignExternalId ──────────────────────────────────────────────────────

    [Test]
    public void TestAssignExternalId_WhenNewSource_AddsAndRaisesEvent()
    {
        var team = TeamBuilder.RedSox();
        team.ClearDomainEvents();

        var extId = new TeamExternalId(TeamExternalIdSource.MlbStatsApi, "111");
        var result = team.AssignExternalId(extId);

        Assert.That(result.IsError, Is.False);
        Assert.That(team.ExternalIds, Contains.Item(extId));
        Assert.That(team.DomainEvents, Has.Some.InstanceOf<TeamExternalIdAssigned>());
    }

    [Test]
    public void TestAssignExternalId_WhenExactMatchExists_IsIdempotent()
    {
        var team = TeamBuilder.WithExternalId(TeamExternalIdSource.MlbStatsApi, "111");
        team.ClearDomainEvents();

        var result = team.AssignExternalId(new TeamExternalId(TeamExternalIdSource.MlbStatsApi, "111"));

        Assert.That(result.IsError, Is.False);
        Assert.That(team.DomainEvents, Is.Empty);
        Assert.That(team.ExternalIds, Has.Exactly(1).Items);
    }

    [Test]
    public void TestAssignExternalId_WhenSourceAlreadyAssignedWithDifferentValue_ReturnsConflict()
    {
        var team = TeamBuilder.WithExternalId(TeamExternalIdSource.MlbStatsApi, "111");

        var result = team.AssignExternalId(new TeamExternalId(TeamExternalIdSource.MlbStatsApi, "999"));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorOr.ErrorType.Conflict));
    }

    // ── RemoveExternalId ──────────────────────────────────────────────────────

    [Test]
    public void TestRemoveExternalId_WhenExists_RemovesAndRaisesEvent()
    {
        var team = TeamBuilder.WithExternalId(TeamExternalIdSource.MlbStatsApi, "111");
        team.ClearDomainEvents();

        var result = team.RemoveExternalId(TeamExternalIdSource.MlbStatsApi);

        Assert.That(result.IsError, Is.False);
        Assert.That(team.ExternalIds, Is.Empty);
        Assert.That(team.DomainEvents, Has.Some.InstanceOf<TeamExternalIdRemoved>());
    }

    [Test]
    public void TestRemoveExternalId_WhenSourceDoesNotExist_IsIdempotent()
    {
        var team = TeamBuilder.RedSox();
        team.ClearDomainEvents();

        var result = team.RemoveExternalId(TeamExternalIdSource.Retrosheet);

        Assert.That(result.IsError, Is.False);
        Assert.That(team.DomainEvents, Is.Empty);
    }

    // ── AddAlias ──────────────────────────────────────────────────────────────

    [Test]
    public void TestAddAlias_WhenNew_AddsAliasAndRaisesEvent()
    {
        var team = TeamBuilder.RedSox();
        team.ClearDomainEvents();

        var result = team.AddAlias("Sox", "manual");

        Assert.That(result.IsError, Is.False);
        Assert.That(team.Aliases, Has.Some.Matches<TeamAlias>(a => a.Value == "Sox"));
        Assert.That(team.DomainEvents, Has.Some.InstanceOf<TeamAliasAdded>());
    }

    [Test]
    public void TestAddAlias_WhenDuplicateNormalized_IsIdempotentAndReturnsExistingId()
    {
        var team = TeamBuilder.RedSox();
        var id1 = team.AddAlias("Sox").Value;
        team.ClearDomainEvents();

        var result = team.AddAlias("SOX"); // same after normalization

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value, Is.EqualTo(id1));
        Assert.That(team.DomainEvents, Is.Empty);
    }

    // ── RemoveAlias ───────────────────────────────────────────────────────────

    [Test]
    public void TestRemoveAlias_WhenNotPrimary_RemovesAndRaisesEvent()
    {
        var team = TeamBuilder.RedSox();
        var aliasId = team.AddAlias("Sox").Value;
        team.ClearDomainEvents();

        var result = team.RemoveAlias(aliasId);

        Assert.That(result.IsError, Is.False);
        Assert.That(team.Aliases, Has.None.Matches<TeamAlias>(a => a.Id.Equals(aliasId)));
        Assert.That(team.DomainEvents, Has.Some.InstanceOf<TeamAliasRemoved>());
    }

    [Test]
    public void TestRemoveAlias_WhenPrimary_ReturnsConflict()
    {
        var team = TeamBuilder.RedSox();
        var primaryId = team.Aliases.Single(a => a.IsPrimary).Id;

        var result = team.RemoveAlias(primaryId);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorOr.ErrorType.Conflict));
    }

    [Test]
    public void TestRemoveAlias_WhenAliasDoesNotExist_IsIdempotent()
    {
        var team = TeamBuilder.RedSox();
        team.ClearDomainEvents();

        var result = team.RemoveAlias(TeamAliasId.New());

        Assert.That(result.IsError, Is.False);
        Assert.That(team.DomainEvents, Is.Empty);
    }

    // ── PromoteAliasToPrimary ─────────────────────────────────────────────────

    [Test]
    public void TestPromoteAliasToPrimary_WhenAliasExists_SwapsPrimary()
    {
        var team = TeamBuilder.RedSox();
        var aliasId = team.AddAlias("Sox").Value;
        team.ClearDomainEvents();

        var result = team.PromoteAliasToPrimary(aliasId);

        Assert.That(result.IsError, Is.False);
        var primary = team.Aliases.Single(a => a.IsPrimary);
        Assert.That(primary.Id, Is.EqualTo(aliasId));
        Assert.That(team.DomainEvents, Has.Some.InstanceOf<TeamAliasPromoted>());
    }

    [Test]
    public void TestPromoteAliasToPrimary_WhenAlreadyPrimary_IsIdempotent()
    {
        var team = TeamBuilder.RedSox();
        var primaryId = team.Aliases.Single(a => a.IsPrimary).Id;
        team.ClearDomainEvents();

        var result = team.PromoteAliasToPrimary(primaryId);

        Assert.That(result.IsError, Is.False);
        Assert.That(team.DomainEvents, Is.Empty);
    }

    [Test]
    public void TestPromoteAliasToPrimary_WhenAliasMissing_ReturnsNotFound()
    {
        var team = TeamBuilder.RedSox();

        var result = team.PromoteAliasToPrimary(TeamAliasId.New());

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorOr.ErrorType.NotFound));
    }

    // ── Multi-period / Angels relocation scenario ──────────────────────────────

    [Test]
    public void TestAngels_FourIdentityPeriods_AllQueriesCorrect()
    {
        var team = TeamBuilder.Angels();

        Assert.That(team.IdentityHistory, Has.Exactly(4).Items);
        Assert.That(team.GetIdentityOn(new DateOnly(1975, 7, 4))!.Nickname, Is.EqualTo("Angels"));
        Assert.That(team.GetIdentityOn(new DateOnly(1975, 7, 4))!.City, Is.EqualTo("California"));
        Assert.That(team.GetIdentityOn(new DateOnly(2000, 6, 1))!.City, Is.EqualTo("Anaheim"));
        Assert.That(team.GetIdentityOn(new DateOnly(2010, 9, 1))!.Nickname, Is.EqualTo("Angels of Anaheim"));
        Assert.That(team.GetIdentityOn(new DateOnly(2026, 1, 1))!.City, Is.EqualTo("Los Angeles"));
        Assert.That(team.GetIdentityOn(new DateOnly(2026, 1, 1))!.Nickname, Is.EqualTo("Angels"));
    }

    [Test]
    public void TestAngels_AliasLedgerContainsAllHistoricalNames()
    {
        var team = TeamBuilder.Angels();

        var normalizedValues = team.Aliases.Select(a => a.NormalizedValue).ToList();
        Assert.That(normalizedValues, Contains.Item("california angels"));
        Assert.That(normalizedValues, Contains.Item("anaheim angels"));
        Assert.That(normalizedValues, Contains.Item("los angeles angels of anaheim"));
        // Current name is primary
        Assert.That(team.Aliases.Single(a => a.IsPrimary).Value, Is.EqualTo("Los Angeles Angels"));
    }

    // ── OccurredAt timestamp injection ────────────────────────────────────────

    [Test]
    public void TestRegister_UsesInjectedTimeProviderForOccurredAt()
    {
        var fakeTime = new FakeTimeProvider(new DateTimeOffset(2026, 4, 8, 12, 0, 0, TimeSpan.Zero));

        var team = DomainTeam.Register("Boston", "Red Sox", "BOS", new DateOnly(1901, 4, 26),
            timeProvider: fakeTime).Value;

        var evt = team.DomainEvents.OfType<TeamRegistered>().Single();
        Assert.That(evt.OccurredAt, Is.EqualTo(new DateTimeOffset(2026, 4, 8, 12, 0, 0, TimeSpan.Zero)));
    }

    // ── Primary-alias invariant guard (ErrorOr paths) ─────────────────────────

    /// <summary>
    /// Uses reflection to corrupt the alias collection after construction so the
    /// primary-alias invariant is broken. Verifies that mutating methods return
    /// ErrorOr errors rather than throwing.
    /// </summary>
    private static void RemovePrimaryAlias(DomainTeam team)
    {
        var field = typeof(DomainTeam).GetField("_aliases", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var aliases = (List<TeamAlias>)field.GetValue(team)!;
        aliases.RemoveAll(a => a.IsPrimary);
    }

    [Test]
    public void TestChangeIdentity_WhenNoPrimaryAlias_ReturnsUnexpectedError()
    {
        var team = TeamBuilder.RedSox();
        RemovePrimaryAlias(team);

        var result = team.ChangeIdentity("Washington", "Nationals", "WSN",
            new DateOnly(2005, 4, 4), IdentityChangeReason.Relocation);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Team.PrimaryAliasInvariantViolated"));
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorOr.ErrorType.Unexpected));
    }

    [Test]
    public void TestPromoteAliasToPrimary_WhenNoPrimaryAlias_ReturnsUnexpectedError()
    {
        var team = TeamBuilder.RedSox();
        var aliasId = team.AddAlias("Sox").Value;
        RemovePrimaryAlias(team);

        var result = team.PromoteAliasToPrimary(aliasId);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("Team.PrimaryAliasInvariantViolated"));
        Assert.That(result.FirstError.Type, Is.EqualTo(ErrorOr.ErrorType.Unexpected));
    }
}
