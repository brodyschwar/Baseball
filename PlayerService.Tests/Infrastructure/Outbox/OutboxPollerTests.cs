namespace PlayerService.Tests.Infrastructure.Outbox;

/// <summary>
/// <see cref="PlayerService.Infrastructure.Outbox.OutboxPoller"/> now claims rows with
/// raw SQL using <c>FOR UPDATE SKIP LOCKED</c> inside an explicit transaction. That
/// behaviour cannot be exercised against an in-memory mock — Postgres row-level locks
/// and the SKIP LOCKED clause have no analogue in <c>MockQueryable</c>. Coverage for the
/// poller belongs in the integration test project against a real PostgreSQL instance,
/// where the multi-replica concurrency guarantee can actually be observed.
/// </summary>
[TestFixture]
public class OutboxPollerTests
{
    [Test]
    [Ignore("OutboxPoller now requires a real PostgreSQL connection (FOR UPDATE SKIP LOCKED). " +
            "Coverage moved to the integration test project.")]
    public void Placeholder() { }
}
