using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SeasonService.Infrastructure.Persistence.PersistenceModels;

namespace SeasonService.Infrastructure.Persistence.Configurations;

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

        // Partial index: only unprocessed rows are included, keeping the index small and the
        // polling scan fast. A full index on (processed_at, occurred_at) grows unboundedly as
        // rows are marked processed; this index stays bounded to the pending backlog.
        builder.HasIndex(m => m.OccurredAt)
               .HasFilter("processed_at IS NULL")
               .HasDatabaseName("ix_outbox_messages_pending");
    }
}
