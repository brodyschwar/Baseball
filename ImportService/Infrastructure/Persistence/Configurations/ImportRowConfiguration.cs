using ImportService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImportService.Infrastructure.Persistence.Configurations;

public class ImportRowConfiguration : IEntityTypeConfiguration<ImportRowPersistenceModel>
{
    public void Configure(EntityTypeBuilder<ImportRowPersistenceModel> builder)
    {
        builder.ToTable("import_rows");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(r => r.ImportJobId).HasColumnName("import_job_id").IsRequired();
        builder.Property(r => r.EntityType).HasColumnName("entity_type").HasMaxLength(50).IsRequired();
        builder.Property(r => r.Source).HasColumnName("source").HasMaxLength(50).IsRequired();
        builder.Property(r => r.ExternalId).HasColumnName("external_id").HasMaxLength(200).IsRequired();
        builder.Property(r => r.RawPayload).HasColumnName("raw_payload").HasColumnType("jsonb").IsRequired();
        builder.Property(r => r.ResolvedAction).HasColumnName("resolved_action").HasColumnType("jsonb");
        builder.Property(r => r.Status).HasColumnName("status").HasMaxLength(50).IsRequired();
        builder.Property(r => r.ErrorMessage).HasColumnName("error_message");
        builder.Property(r => r.ProcessedAt).HasColumnName("processed_at");
        builder.Property(r => r.Priority).HasColumnName("priority").IsRequired();
        builder.Property(r => r.CreatedAt).HasColumnName("created_at").IsRequired();

        // Primary polling worker index: priority-ordered pending rows, then insertion order
        builder.HasIndex(r => new { r.Status, r.Priority, r.CreatedAt })
            .HasDatabaseName("ix_import_rows_status_priority_created_at");

        // GetImportJobRows query
        builder.HasIndex(r => r.ImportJobId)
            .HasDatabaseName("ix_import_rows_import_job_id");

        // Uniqueness: same external_id cannot appear twice within one job
        builder.HasIndex(r => new { r.ImportJobId, r.ExternalId })
            .IsUnique()
            .HasDatabaseName("uq_import_rows_job_external_id");

        builder.HasOne<ImportJobPersistenceModel>()
            .WithMany()
            .HasForeignKey(r => r.ImportJobId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
