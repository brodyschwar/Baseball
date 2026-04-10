using Microsoft.EntityFrameworkCore;
using SeasonService.Infrastructure.Persistence.Configurations;
using SeasonService.Infrastructure.Persistence.PersistenceModels;

namespace SeasonServiceTests.Infrastructure.Persistence.Configurations;

[TestFixture]
public class OutboxMessageConfigurationTests
{
    [Test]
    public void Configure_PendingIndex_IsPartialFilteredOnNullProcessedAt()
    {
        var modelBuilder = new ModelBuilder();
        new OutboxMessageConfiguration().Configure(
            modelBuilder.Entity<OutboxMessagePersistenceModel>());

        var entityType = modelBuilder.Model
            .FindEntityType(typeof(OutboxMessagePersistenceModel))!;

        var index = entityType.GetIndexes()
            .Single(i => i.GetDatabaseName() == "ix_outbox_messages_pending");

        Assert.That(index.GetFilter(), Is.EqualTo("processed_at IS NULL"),
            "Pending outbox index must be a partial index filtered on processed_at IS NULL " +
            "so it only contains unprocessed rows.");
    }

    [Test]
    public void Configure_PendingIndex_IsOnOccurredAtOnly()
    {
        var modelBuilder = new ModelBuilder();
        new OutboxMessageConfiguration().Configure(
            modelBuilder.Entity<OutboxMessagePersistenceModel>());

        var entityType = modelBuilder.Model
            .FindEntityType(typeof(OutboxMessagePersistenceModel))!;

        var index = entityType.GetIndexes()
            .Single(i => i.GetDatabaseName() == "ix_outbox_messages_pending");

        Assert.That(index.Properties, Has.Count.EqualTo(1));
        Assert.That(index.Properties[0].Name,
            Is.EqualTo(nameof(OutboxMessagePersistenceModel.OccurredAt)));
    }
}
