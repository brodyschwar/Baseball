using LeagueService.Application.Mappers;
using LeagueService.Domain;
using LeagueService.Domain.Enums;
using LeagueService.Domain.Events;
using LeagueService.Domain.ValueObjects;
using Contract = Baseball.Contracts.League.Events;

namespace LeagueServiceTests.Application.Mappers;

[TestFixture]
public class LeagueOutboxEventMapperTests
{
    private readonly LeagueOutboxEventMapper _mapper = new();

    private static readonly LeagueId          SomeLeagueId     = LeagueId.New();
    private static readonly LeagueStructureId SomeStructureId  = LeagueStructureId.New();
    private static readonly ConferenceId      SomeConferenceId = ConferenceId.New();
    private static readonly DivisionId        SomeDivisionId   = DivisionId.New();
    private static readonly DateTimeOffset    Now              = DateTimeOffset.UtcNow;

    // ── LeagueRegistered ──────────────────────────────────────────────────────

    [Test]
    public void ToContract_LeagueRegistered_MapsAllFields()
    {
        var e = new LeagueRegistered(SomeLeagueId, "American League", "AL", Now);

        var result = _mapper.ToContract(e);

        Assert.That(result, Is.InstanceOf<Contract.LeagueRegistered>());
        var c = (Contract.LeagueRegistered)result;
        Assert.That(c.LeagueId,     Is.EqualTo(SomeLeagueId.Value));
        Assert.That(c.Name,         Is.EqualTo("American League"));
        Assert.That(c.Abbreviation, Is.EqualTo("AL"));
        Assert.That(c.OccurredAt,   Is.EqualTo(Now));
    }

    // ── LeagueRenamed ─────────────────────────────────────────────────────────

    [Test]
    public void ToContract_LeagueRenamed_MapsAllFields()
    {
        var e = new LeagueRenamed(SomeLeagueId, "Old Name", "New Name", Now);

        var result = _mapper.ToContract(e);

        Assert.That(result, Is.InstanceOf<Contract.LeagueRenamed>());
        var c = (Contract.LeagueRenamed)result;
        Assert.That(c.LeagueId,   Is.EqualTo(SomeLeagueId.Value));
        Assert.That(c.OldName,    Is.EqualTo("Old Name"));
        Assert.That(c.NewName,    Is.EqualTo("New Name"));
        Assert.That(c.OccurredAt, Is.EqualTo(Now));
    }

    // ── LeagueStructureAdded ──────────────────────────────────────────────────

    [Test]
    public void ToContract_LeagueStructureAdded_MapsAllFields()
    {
        var effectiveFrom = new DateOnly(2025, 1, 1);
        var e = new LeagueStructureAdded(SomeLeagueId, SomeStructureId, effectiveFrom, Now);

        var result = _mapper.ToContract(e);

        Assert.That(result, Is.InstanceOf<Contract.LeagueStructureAdded>());
        var c = (Contract.LeagueStructureAdded)result;
        Assert.That(c.LeagueId,      Is.EqualTo(SomeLeagueId.Value));
        Assert.That(c.StructureId,   Is.EqualTo(SomeStructureId.Value));
        Assert.That(c.EffectiveFrom, Is.EqualTo(effectiveFrom));
        Assert.That(c.OccurredAt,    Is.EqualTo(Now));
    }

    // ── LeagueStructureDeactivated ────────────────────────────────────────────

    [Test]
    public void ToContract_LeagueStructureDeactivated_MapsAllFields()
    {
        var effectiveTo = new DateOnly(2025, 12, 31);
        var e = new LeagueStructureDeactivated(SomeLeagueId, SomeStructureId, effectiveTo, Now);

        var result = _mapper.ToContract(e);

        Assert.That(result, Is.InstanceOf<Contract.LeagueStructureDeactivated>());
        var c = (Contract.LeagueStructureDeactivated)result;
        Assert.That(c.LeagueId,    Is.EqualTo(SomeLeagueId.Value));
        Assert.That(c.StructureId, Is.EqualTo(SomeStructureId.Value));
        Assert.That(c.EffectiveTo, Is.EqualTo(effectiveTo));
        Assert.That(c.OccurredAt,  Is.EqualTo(Now));
    }

    // ── ConferenceAdded ───────────────────────────────────────────────────────

    [Test]
    public void ToContract_ConferenceAdded_MapsAllFields()
    {
        var e = new ConferenceAdded(SomeLeagueId, SomeStructureId, SomeConferenceId, "East", Now);

        var result = _mapper.ToContract(e);

        Assert.That(result, Is.InstanceOf<Contract.ConferenceAdded>());
        var c = (Contract.ConferenceAdded)result;
        Assert.That(c.LeagueId,       Is.EqualTo(SomeLeagueId.Value));
        Assert.That(c.StructureId,    Is.EqualTo(SomeStructureId.Value));
        Assert.That(c.ConferenceId,   Is.EqualTo(SomeConferenceId.Value));
        Assert.That(c.ConferenceName, Is.EqualTo("East"));
        Assert.That(c.OccurredAt,     Is.EqualTo(Now));
    }

    // ── ConferenceRenamed ─────────────────────────────────────────────────────

    [Test]
    public void ToContract_ConferenceRenamed_MapsAllFields()
    {
        var e = new ConferenceRenamed(SomeLeagueId, SomeStructureId, SomeConferenceId, "East", "Eastern", Now);

        var result = _mapper.ToContract(e);

        Assert.That(result, Is.InstanceOf<Contract.ConferenceRenamed>());
        var c = (Contract.ConferenceRenamed)result;
        Assert.That(c.LeagueId,     Is.EqualTo(SomeLeagueId.Value));
        Assert.That(c.StructureId,  Is.EqualTo(SomeStructureId.Value));
        Assert.That(c.ConferenceId, Is.EqualTo(SomeConferenceId.Value));
        Assert.That(c.OldName,      Is.EqualTo("East"));
        Assert.That(c.NewName,      Is.EqualTo("Eastern"));
        Assert.That(c.OccurredAt,   Is.EqualTo(Now));
    }

    // ── DivisionAdded ─────────────────────────────────────────────────────────

    [Test]
    public void ToContract_DivisionAdded_MapsAllFields()
    {
        var e = new DivisionAdded(SomeLeagueId, SomeStructureId, SomeConferenceId, SomeDivisionId, "East", Now);

        var result = _mapper.ToContract(e);

        Assert.That(result, Is.InstanceOf<Contract.DivisionAdded>());
        var c = (Contract.DivisionAdded)result;
        Assert.That(c.LeagueId,     Is.EqualTo(SomeLeagueId.Value));
        Assert.That(c.StructureId,  Is.EqualTo(SomeStructureId.Value));
        Assert.That(c.ConferenceId, Is.EqualTo(SomeConferenceId.Value));
        Assert.That(c.DivisionId,   Is.EqualTo(SomeDivisionId.Value));
        Assert.That(c.DivisionName, Is.EqualTo("East"));
        Assert.That(c.OccurredAt,   Is.EqualTo(Now));
    }

    // ── DivisionRenamed ───────────────────────────────────────────────────────

    [Test]
    public void ToContract_DivisionRenamed_MapsAllFields()
    {
        var e = new DivisionRenamed(SomeLeagueId, SomeStructureId, SomeConferenceId, SomeDivisionId, "East", "Eastern", Now);

        var result = _mapper.ToContract(e);

        Assert.That(result, Is.InstanceOf<Contract.DivisionRenamed>());
        var c = (Contract.DivisionRenamed)result;
        Assert.That(c.LeagueId,     Is.EqualTo(SomeLeagueId.Value));
        Assert.That(c.StructureId,  Is.EqualTo(SomeStructureId.Value));
        Assert.That(c.ConferenceId, Is.EqualTo(SomeConferenceId.Value));
        Assert.That(c.DivisionId,   Is.EqualTo(SomeDivisionId.Value));
        Assert.That(c.OldName,      Is.EqualTo("East"));
        Assert.That(c.NewName,      Is.EqualTo("Eastern"));
        Assert.That(c.OccurredAt,   Is.EqualTo(Now));
    }

    // ── LeagueExternalIdAssigned ──────────────────────────────────────────────

    [Test]
    public void ToContract_LeagueExternalIdAssigned_MapsSourceEnumAndValue()
    {
        var e = new LeagueExternalIdAssigned(SomeLeagueId, LeagueExternalIdSource.MlbStatsApi, "1", Now);

        var result = _mapper.ToContract(e);

        Assert.That(result, Is.InstanceOf<Contract.LeagueExternalIdAssigned>());
        var c = (Contract.LeagueExternalIdAssigned)result;
        Assert.That(c.LeagueId,   Is.EqualTo(SomeLeagueId.Value));
        Assert.That((int)c.Source, Is.EqualTo((int)LeagueExternalIdSource.MlbStatsApi));
        Assert.That(c.Value,      Is.EqualTo("1"));
        Assert.That(c.OccurredAt, Is.EqualTo(Now));
    }

    // ── LeagueExternalIdRemoved ───────────────────────────────────────────────

    [Test]
    public void ToContract_LeagueExternalIdRemoved_MapsSourceEnum()
    {
        var e = new LeagueExternalIdRemoved(SomeLeagueId, LeagueExternalIdSource.Retrosheet, Now);

        var result = _mapper.ToContract(e);

        Assert.That(result, Is.InstanceOf<Contract.LeagueExternalIdRemoved>());
        var c = (Contract.LeagueExternalIdRemoved)result;
        Assert.That(c.LeagueId,    Is.EqualTo(SomeLeagueId.Value));
        Assert.That((int)c.Source, Is.EqualTo((int)LeagueExternalIdSource.Retrosheet));
        Assert.That(c.OccurredAt,  Is.EqualTo(Now));
    }

    // ── Unknown event ─────────────────────────────────────────────────────────

    [Test]
    public void ToContract_UnknownEvent_ThrowsInvalidOperationException()
    {
        var unknownEvent = new UnknownDomainEvent();

        Assert.Throws<InvalidOperationException>(() => _mapper.ToContract(unknownEvent));
    }

    private class UnknownDomainEvent : IDomainEvent
    {
        public DateTimeOffset OccurredAt => DateTimeOffset.UtcNow;
    }
}
