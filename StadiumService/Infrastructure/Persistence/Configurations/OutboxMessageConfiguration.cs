using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StadiumService.Infrastructure.Persistence.PersistenceModels;

namespace StadiumService.Infrastructure.Persistence.Configurations;

public class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessagePersistenceModel>
{
    public void Configure(EntityTypeBuilder<OutboxMessagePersistenceModel> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id).HasColumnName("id");
        builder.Property(m => m.EventType).HasColumnName("event_type").HasMaxLength(512).IsRequired();
        builder.Property(m => m.Payload).HasColumnName("payload").IsRequired();
        builder.Property(m => m.OccurredAt).HasColumnName("occurred_at").IsRequired();
        builder.Property(m => m.ProcessedAt).HasColumnName("processed_at");

        // Partial index: the poller only scans unprocessed rows.
        builder.HasIndex(m => new { m.ProcessedAt, m.OccurredAt })
               .HasDatabaseName("ix_outbox_messages_pending")
               .HasFilter("processed_at IS NULL");
    }
}
