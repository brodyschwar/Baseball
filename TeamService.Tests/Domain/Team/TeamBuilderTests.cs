using TeamService.Domain;
using TeamService.Domain.Team;
using TeamService.Domain.ValueObjects;
using DomainTeam = TeamService.Domain.Team.Team;

namespace TeamServiceTests.Domain.Team;

[TestFixture]
public class TeamBuilderTests
{
    // Minimal valid parts needed to satisfy invariants.
    private static TeamIdentityPeriod ValidPeriod(string nickname = "Red Sox") =>
        new(TeamIdentityPeriodId.New(), "Boston", nickname, "BOS", changeReason: null,
            new DateOnly(1901, 4, 26), effectiveTo: null);

    private static TeamAlias ValidPrimaryAlias(string value = "Boston Red Sox") =>
        new(TeamAliasId.New(), value, source: null, isPrimary: true);

    // ── WithId ───────────────────────────────────────────────────────────────

    [Test]
    public void Build_WithExplicitId_UsesProvidedId()
    {
        var id = TeamId.New();

        var team = DomainTeam.Builder.New()
            .WithId(id)
            .WithIdentityHistory([ValidPeriod()])
            .WithAliases([ValidPrimaryAlias()])
            .Build();

        Assert.That(team.Id, Is.EqualTo(id));
    }

    [Test]
    public void Build_WithoutExplicitId_MintsNonEmptyId()
    {
        var team = DomainTeam.Builder.New()
            .WithIdentityHistory([ValidPeriod()])
            .WithAliases([ValidPrimaryAlias()])
            .Build();

        Assert.That(team.Id.Value, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public void Build_TwoCallsWithoutExplicitId_ProduceDifferentIds()
    {
        var t1 = DomainTeam.Builder.New()
            .WithIdentityHistory([ValidPeriod()])
            .WithAliases([ValidPrimaryAlias()])
            .Build();

        var period2 = new TeamIdentityPeriod(
            TeamIdentityPeriodId.New(), "New York", "Yankees", "NYY", changeReason: null,
            new DateOnly(1903, 4, 22), effectiveTo: null);
        var t2 = DomainTeam.Builder.New()
            .WithIdentityHistory([period2])
            .WithAliases([ValidPrimaryAlias("New York Yankees")])
            .Build();

        Assert.That(t1.Id, Is.Not.EqualTo(t2.Id));
    }

    // ── Invariant enforcement ────────────────────────────────────────────────

    [Test]
    public void Build_WithEmptyIdentityHistory_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            DomainTeam.Builder.New()
                .WithAliases([ValidPrimaryAlias()])
                .Build());
    }

    [Test]
    public void Build_WithEmptyAliases_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() =>
            DomainTeam.Builder.New()
                .WithIdentityHistory([ValidPeriod()])
                .Build());
    }

    [Test]
    public void Build_WithNoPrimaryAlias_ThrowsDomainException()
    {
        var nonPrimary = new TeamAlias(TeamAliasId.New(), "BOS", source: null, isPrimary: false);

        Assert.Throws<DomainException>(() =>
            DomainTeam.Builder.New()
                .WithIdentityHistory([ValidPeriod()])
                .WithAliases([nonPrimary])
                .Build());
    }

    // ── No domain events on bare Build() ────────────────────────────────────

    [Test]
    public void Build_DoesNotRaiseDomainEvents()
    {
        var team = DomainTeam.Builder.New()
            .WithIdentityHistory([ValidPeriod()])
            .WithAliases([ValidPrimaryAlias()])
            .Build();

        Assert.That(team.DomainEvents, Is.Empty);
    }

    // ── Register / Rehydrate delegate to Builder ─────────────────────────────

    [Test]
    public void Register_ProducesNonEmptyId()
    {
        var result = DomainTeam.Register("Boston", "Red Sox", "BOS", new DateOnly(1901, 4, 26));

        Assert.That(result.IsError, Is.False);
        Assert.That(result.Value.Id.Value, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public void Rehydrate_UsesSuppliedId()
    {
        var id = TeamId.New();

        var team = DomainTeam.Rehydrate(id, [ValidPeriod()], [ValidPrimaryAlias()], []);

        Assert.That(team.Id, Is.EqualTo(id));
    }

    [Test]
    public void Rehydrate_DoesNotRaiseDomainEvents()
    {
        var team = DomainTeam.Rehydrate(
            TeamId.New(), [ValidPeriod()], [ValidPrimaryAlias()], []);

        Assert.That(team.DomainEvents, Is.Empty);
    }
}
