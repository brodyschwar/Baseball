using LeagueService.Domain.Enums;
using LeagueService.Domain.Events;
using LeagueService.Domain.ValueObjects;
using LeagueServiceTests.Builders;
using Microsoft.Extensions.Time.Testing;
using Conference = LeagueService.Domain.League.Conference;
using Division = LeagueService.Domain.League.Division;
using League = LeagueService.Domain.League.League;
using LeagueExternalId = LeagueService.Domain.ValueObjects.LeagueExternalId;

namespace LeagueServiceTests.Domain.LeagueAggregate;

[TestFixture]
public class LeagueTests
{
    private static readonly FakeTimeProvider FakeTime =
        new(new DateTimeOffset(2026, 4, 8, 0, 0, 0, TimeSpan.Zero));

    // ── Register ──────────────────────────────────────────────────────────────

    [Test]
    public void TestRegister_WhenValid_CreatesLeagueAndRaisesEvent()
    {
        var result = League.Register("Major League Baseball", "MLB", FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Name, Is.EqualTo("Major League Baseball"));
        Assert.That(result.Value.Abbreviation, Is.EqualTo("MLB"));
        Assert.That(result.Value.Structures, Is.Empty);
        Assert.That(result.Value.ExternalIds, Is.Empty);
        Assert.That(result.Value.DomainEvents, Has.Exactly(1).InstanceOf<LeagueRegistered>());
    }

    [Test]
    public void TestRegister_TrimsWhitespace()
    {
        var result = League.Register("  Major League Baseball  ", "  MLB  ");

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Name, Is.EqualTo("Major League Baseball"));
        Assert.That(result.Value.Abbreviation, Is.EqualTo("MLB"));
    }

    [Test]
    public void TestRegister_WhenNameIsEmpty_ReturnsError()
    {
        var result = League.Register("", "MLB");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.NameRequired"));
    }

    [Test]
    public void TestRegister_WhenNameExceedsMaxLength_ReturnsError()
    {
        var result = League.Register(new string('x', League.MaxNameLength + 1), "MLB");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.NameTooLong"));
    }

    [Test]
    public void TestRegister_WhenAbbreviationIsEmpty_ReturnsError()
    {
        var result = League.Register("Major League Baseball", "");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.AbbreviationRequired"));
    }

    [Test]
    public void TestRegister_WhenAbbreviationExceedsMaxLength_ReturnsError()
    {
        var result = League.Register("Major League Baseball", new string('x', League.MaxAbbreviationLength + 1));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.AbbreviationTooLong"));
    }

    // ── Rename ────────────────────────────────────────────────────────────────

    [Test]
    public void TestRename_WhenNewNameDiffers_RenamesAndRaisesEvent()
    {
        var league = LeagueBuilder.Mlb();
        league.ClearDomainEvents();

        var result = league.Rename("MLB Updated", FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(league.Name, Is.EqualTo("MLB Updated"));
        var ev = league.DomainEvents.OfType<LeagueRenamed>().Single();
        Assert.That(ev.OldName, Is.EqualTo("Major League Baseball"));
        Assert.That(ev.NewName, Is.EqualTo("MLB Updated"));
    }

    [Test]
    public void TestRename_WhenNameUnchanged_DoesNotRaiseEvent()
    {
        var league = LeagueBuilder.Mlb();
        league.ClearDomainEvents();

        var result = league.Rename("Major League Baseball");

        Assert.That(result.IsError, Is.False);
        Assert.That(league.DomainEvents, Is.Empty);
    }

    [Test]
    public void TestRename_WhenNameIsEmpty_ReturnsError()
    {
        var result = LeagueBuilder.Mlb().Rename("");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.NameRequired"));
    }

    // ── AddLeagueStructure ────────────────────────────────────────────────────

    [Test]
    public void TestAddLeagueStructure_WhenNoOpenStructure_AddsAndRaisesEvent()
    {
        var league = LeagueBuilder.Mlb();
        league.ClearDomainEvents();
        var from = new DateOnly(1969, 1, 1);

        var result = league.AddLeagueStructure(from, FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(league.Structures, Has.Count.EqualTo(1));
        Assert.That(league.Structures[0].EffectiveFrom, Is.EqualTo(from));
        Assert.That(league.Structures[0].IsActive, Is.True);

        var ev = league.DomainEvents.OfType<LeagueStructureAdded>().Single();
        Assert.That(ev.StructureId, Is.EqualTo(result.Value));
        Assert.That(ev.EffectiveFrom, Is.EqualTo(from));
    }

    [Test]
    public void TestAddLeagueStructure_WhenOpenStructureAlreadyExists_ReturnsConflictError()
    {
        var (league, _) = LeagueBuilder.MlbWithStructure();

        var result = league.AddLeagueStructure(new DateOnly(2000, 1, 1));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.OpenStructureAlreadyExists"));
    }

    [Test]
    public void TestAddLeagueStructure_AfterDeactivatingPrevious_Succeeds()
    {
        var (league, structureId) = LeagueBuilder.MlbWithStructure();
        league.DeactivateLeagueStructure(structureId, new DateOnly(1993, 12, 31));
        league.ClearDomainEvents();

        var result = league.AddLeagueStructure(new DateOnly(1994, 1, 1));

        Assert.That(result.IsError, Is.False);
        Assert.That(league.Structures, Has.Count.EqualTo(2));
    }

    // ── DeactivateLeagueStructure ─────────────────────────────────────────────

    [Test]
    public void TestDeactivateLeagueStructure_WhenValid_DeactivatesAndRaisesEvent()
    {
        var (league, structureId) = LeagueBuilder.MlbWithStructure();
        var effectiveTo = new DateOnly(1993, 12, 31);

        var result = league.DeactivateLeagueStructure(structureId, effectiveTo, FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(league.Structures.Single().IsActive, Is.False);
        Assert.That(league.Structures.Single().EffectiveTo, Is.EqualTo(effectiveTo));

        var ev = league.DomainEvents.OfType<LeagueStructureDeactivated>().Single();
        Assert.That(ev.StructureId, Is.EqualTo(structureId));
        Assert.That(ev.EffectiveTo, Is.EqualTo(effectiveTo));
    }

    [Test]
    public void TestDeactivateLeagueStructure_WhenAlreadyDeactivated_ReturnsConflictError()
    {
        var (league, structureId) = LeagueBuilder.MlbWithStructure();
        league.DeactivateLeagueStructure(structureId, new DateOnly(1993, 12, 31));
        league.ClearDomainEvents();

        var result = league.DeactivateLeagueStructure(structureId, new DateOnly(1994, 1, 1));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.StructureAlreadyDeactivated"));
    }

    [Test]
    public void TestDeactivateLeagueStructure_WhenNotFound_ReturnsError()
    {
        var league = LeagueBuilder.Mlb();

        var result = league.DeactivateLeagueStructure(LeagueStructureId.New(), new DateOnly(2000, 1, 1));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.StructureNotFound"));
    }

    [Test]
    public void TestDeactivateLeagueStructure_WhenEffectiveToIsOnEffectiveFrom_ReturnsError()
    {
        var (league, structureId) = LeagueBuilder.MlbWithStructure();

        // EffectiveFrom is 1969-01-01 — using the same date should fail
        var result = league.DeactivateLeagueStructure(structureId, new DateOnly(1969, 1, 1));

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.StructureDeactivatedBeforeStart"));
    }

    // ── AddConference ─────────────────────────────────────────────────────────

    [Test]
    public void TestAddConference_WhenValid_AddsConferenceAndRaisesEvent()
    {
        var (league, structureId) = LeagueBuilder.MlbWithStructure();

        var result = league.AddConference(structureId, "American League", FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(league.Structures.Single().Conferences, Has.Count.EqualTo(1));
        Assert.That(league.Structures.Single().Conferences[0].Name, Is.EqualTo("American League"));

        var ev = league.DomainEvents.OfType<ConferenceAdded>().Single();
        Assert.That(ev.StructureId, Is.EqualTo(structureId));
        Assert.That(ev.ConferenceId, Is.EqualTo(result.Value));
        Assert.That(ev.ConferenceName, Is.EqualTo("American League"));
    }

    [Test]
    public void TestAddConference_WhenStructureNotFound_ReturnsError()
    {
        var league = LeagueBuilder.Mlb();

        var result = league.AddConference(LeagueStructureId.New(), "AL");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.StructureNotFound"));
    }

    [Test]
    public void TestAddConference_WhenStructureIsDeactivated_ReturnsError()
    {
        var (league, structureId) = LeagueBuilder.MlbWithStructure();
        league.DeactivateLeagueStructure(structureId, new DateOnly(1993, 12, 31));
        league.ClearDomainEvents();

        var result = league.AddConference(structureId, "American League");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.StructureNotActive"));
    }

    [Test]
    public void TestAddConference_WhenNameIsEmpty_ReturnsError()
    {
        var (league, structureId) = LeagueBuilder.MlbWithStructure();

        var result = league.AddConference(structureId, "");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.ConferenceNameRequired"));
    }

    [Test]
    public void TestAddConference_WhenDuplicateNameInSameStructure_ReturnsConflictError()
    {
        var (league, structureId) = LeagueBuilder.MlbWithStructure();
        league.AddConference(structureId, "American League");
        league.ClearDomainEvents();

        var result = league.AddConference(structureId, "American League");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.ConferenceNameDuplicate"));
    }

    [Test]
    public void TestAddConference_WhenNameMatchesCaseInsensitively_ReturnsConflictError()
    {
        var (league, structureId) = LeagueBuilder.MlbWithStructure();
        league.AddConference(structureId, "American League");
        league.ClearDomainEvents();

        var result = league.AddConference(structureId, "AMERICAN LEAGUE");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.ConferenceNameDuplicate"));
    }

    // ── AddDivision ───────────────────────────────────────────────────────────

    [Test]
    public void TestAddDivision_WhenValid_AddsDivisionAndRaisesEvent()
    {
        var (league, structureId, alId, _, _, _) = LeagueBuilder.MlbWithConferencesAndDivisions();

        var result = league.AddDivision(structureId, alId, "AL Central", FakeTime);

        Assert.That(result.IsError, Is.False);
        var conference = league.Structures.Single().Conferences.Single(c => c.Id == alId);
        Assert.That(conference.Divisions, Has.Some.Matches<Division>(d => d.Name == "AL Central"));

        var ev = league.DomainEvents.OfType<DivisionAdded>().Single();
        Assert.That(ev.StructureId, Is.EqualTo(structureId));
        Assert.That(ev.ConferenceId, Is.EqualTo(alId));
        Assert.That(ev.DivisionId, Is.EqualTo(result.Value));
        Assert.That(ev.DivisionName, Is.EqualTo("AL Central"));
    }

    [Test]
    public void TestAddDivision_WhenStructureNotFound_ReturnsError()
    {
        var league = LeagueBuilder.Mlb();

        var result = league.AddDivision(LeagueStructureId.New(), ConferenceId.New(), "AL East");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.StructureNotFound"));
    }

    [Test]
    public void TestAddDivision_WhenConferenceNotFoundInStructure_ReturnsError()
    {
        var (league, structureId) = LeagueBuilder.MlbWithStructure();

        var result = league.AddDivision(structureId, ConferenceId.New(), "AL East");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.ConferenceNotFound"));
    }

    [Test]
    public void TestAddDivision_WhenStructureIsDeactivated_ReturnsError()
    {
        var (league, structureId, alId, _, _, _) = LeagueBuilder.MlbWithConferencesAndDivisions();
        league.DeactivateLeagueStructure(structureId, new DateOnly(1993, 12, 31));
        league.ClearDomainEvents();

        var result = league.AddDivision(structureId, alId, "AL Central");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.StructureNotActive"));
    }

    [Test]
    public void TestAddDivision_WhenNameIsEmpty_ReturnsError()
    {
        var (league, structureId, alId, _, _, _) = LeagueBuilder.MlbWithConferencesAndDivisions();

        var result = league.AddDivision(structureId, alId, "");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.DivisionNameRequired"));
    }

    [Test]
    public void TestAddDivision_WhenDuplicateNameInSameConference_ReturnsConflictError()
    {
        var (league, structureId, alId, _, _, _) = LeagueBuilder.MlbWithConferencesAndDivisions();

        var result = league.AddDivision(structureId, alId, "AL East");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.DivisionNameDuplicate"));
    }

    // ── RenameConference ──────────────────────────────────────────────────────

    [Test]
    public void TestRenameConference_WhenValid_RenamesAndRaisesEvent()
    {
        var (league, structureId, alId, _, _, _) = LeagueBuilder.MlbWithConferencesAndDivisions();

        var result = league.RenameConference(alId, "AL Renamed", FakeTime);

        Assert.That(result.IsError, Is.False);
        var conference = league.Structures.Single().Conferences.Single(c => c.Id == alId);
        Assert.That(conference.Name, Is.EqualTo("AL Renamed"));

        var ev = league.DomainEvents.OfType<ConferenceRenamed>().Single();
        Assert.That(ev.StructureId, Is.EqualTo(structureId));
        Assert.That(ev.ConferenceId, Is.EqualTo(alId));
        Assert.That(ev.OldName, Is.EqualTo("American League"));
        Assert.That(ev.NewName, Is.EqualTo("AL Renamed"));
    }

    [Test]
    public void TestRenameConference_WhenConferenceNotFound_ReturnsError()
    {
        var league = LeagueBuilder.Mlb();

        var result = league.RenameConference(ConferenceId.New(), "New Name");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.ConferenceNotFound"));
    }

    [Test]
    public void TestRenameConference_WhenNameIsEmpty_ReturnsError()
    {
        var (league, _, alId, _, _, _) = LeagueBuilder.MlbWithConferencesAndDivisions();

        var result = league.RenameConference(alId, "");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.ConferenceNameRequired"));
    }

    [Test]
    public void TestRenameConference_SearchesAcrossDeactivatedStructures()
    {
        // Rename should work even on conferences in deactivated structures (e.g., data corrections)
        var (league, structureId, alId, _, _, _) = LeagueBuilder.MlbWithConferencesAndDivisions();
        league.DeactivateLeagueStructure(structureId, new DateOnly(1993, 12, 31));
        league.ClearDomainEvents();

        var result = league.RenameConference(alId, "AL Historical");

        Assert.That(result.IsError, Is.False);
    }

    // ── RenameDivision ────────────────────────────────────────────────────────

    [Test]
    public void TestRenameDivision_WhenValid_RenamesAndRaisesEvent()
    {
        var (league, structureId, alId, _, alEastId, _) = LeagueBuilder.MlbWithConferencesAndDivisions();

        var result = league.RenameDivision(alEastId, "AL East Renamed", FakeTime);

        Assert.That(result.IsError, Is.False);
        var division = league.Structures.Single().Conferences
            .Single(c => c.Id == alId).Divisions.Single(d => d.Id == alEastId);
        Assert.That(division.Name, Is.EqualTo("AL East Renamed"));

        var ev = league.DomainEvents.OfType<DivisionRenamed>().Single();
        Assert.That(ev.StructureId, Is.EqualTo(structureId));
        Assert.That(ev.ConferenceId, Is.EqualTo(alId));
        Assert.That(ev.DivisionId, Is.EqualTo(alEastId));
        Assert.That(ev.OldName, Is.EqualTo("AL East"));
        Assert.That(ev.NewName, Is.EqualTo("AL East Renamed"));
    }

    [Test]
    public void TestRenameDivision_WhenDivisionNotFound_ReturnsError()
    {
        var league = LeagueBuilder.Mlb();

        var result = league.RenameDivision(DivisionId.New(), "New Name");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.DivisionNotFound"));
    }

    [Test]
    public void TestRenameDivision_WhenNameIsEmpty_ReturnsError()
    {
        var (league, _, _, _, alEastId, _) = LeagueBuilder.MlbWithConferencesAndDivisions();

        var result = league.RenameDivision(alEastId, "");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.DivisionNameRequired"));
    }

    // ── AssignExternalId ──────────────────────────────────────────────────────

    [Test]
    public void TestAssignExternalId_WhenNew_AddsAndRaisesEvent()
    {
        var league = LeagueBuilder.Mlb();
        league.ClearDomainEvents();

        var result = league.AssignExternalId(LeagueExternalIdSource.MlbStatsApi, "ML", FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(league.ExternalIds, Has.Exactly(1).Matches<LeagueExternalId>(e =>
            e.Source == LeagueExternalIdSource.MlbStatsApi && e.Value == "ML"));
        Assert.That(league.DomainEvents, Has.Exactly(1).InstanceOf<LeagueExternalIdAssigned>());
    }

    [Test]
    public void TestAssignExternalId_WhenIdempotentSamePair_ReturnsSuccessWithoutEvent()
    {
        var league = LeagueBuilder.Mlb();
        league.AssignExternalId(LeagueExternalIdSource.MlbStatsApi, "ML");
        league.ClearDomainEvents();

        var result = league.AssignExternalId(LeagueExternalIdSource.MlbStatsApi, "ML");

        Assert.That(result.IsError, Is.False);
        Assert.That(league.DomainEvents, Is.Empty);
    }

    [Test]
    public void TestAssignExternalId_WhenSourceAlreadyHasDifferentValue_ReturnsConflictError()
    {
        var league = LeagueBuilder.Mlb();
        league.AssignExternalId(LeagueExternalIdSource.MlbStatsApi, "ML");
        league.ClearDomainEvents();

        var result = league.AssignExternalId(LeagueExternalIdSource.MlbStatsApi, "MLB");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.ExternalIdSourceTaken"));
    }

    [Test]
    public void TestAssignExternalId_WhenValueIsEmpty_ReturnsError()
    {
        var result = LeagueBuilder.Mlb().AssignExternalId(LeagueExternalIdSource.MlbStatsApi, "");

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.ExternalIdValueRequired"));
    }

    // ── RemoveExternalId ──────────────────────────────────────────────────────

    [Test]
    public void TestRemoveExternalId_WhenPresent_RemovesAndRaisesEvent()
    {
        var league = LeagueBuilder.Mlb();
        league.AssignExternalId(LeagueExternalIdSource.MlbStatsApi, "ML");
        league.ClearDomainEvents();

        var result = league.RemoveExternalId(LeagueExternalIdSource.MlbStatsApi, FakeTime);

        Assert.That(result.IsError, Is.False);
        Assert.That(league.ExternalIds, Is.Empty);
        Assert.That(league.DomainEvents, Has.Exactly(1).InstanceOf<LeagueExternalIdRemoved>());
    }

    [Test]
    public void TestRemoveExternalId_WhenNotPresent_ReturnsNotFoundError()
    {
        var result = LeagueBuilder.Mlb().RemoveExternalId(LeagueExternalIdSource.MlbStatsApi);

        Assert.That(result.IsError, Is.True);
        Assert.That(result.FirstError.Code, Is.EqualTo("League.ExternalIdNotFound"));
    }

    // ── Domain events ─────────────────────────────────────────────────────────

    [Test]
    public void TestRehydrate_DoesNotRaiseDomainEvents()
    {
        var league = League.Rehydrate(
            LeagueId.New(), "Major League Baseball", "MLB",
            structures: [], externalIds: []);

        Assert.That(league.DomainEvents, Is.Empty);
    }

    [Test]
    public void TestClearDomainEvents_ClearsAllRaisedEvents()
    {
        var league = LeagueBuilder.Mlb();
        Assert.That(league.DomainEvents, Is.Not.Empty);

        league.ClearDomainEvents();

        Assert.That(league.DomainEvents, Is.Empty);
    }
}
