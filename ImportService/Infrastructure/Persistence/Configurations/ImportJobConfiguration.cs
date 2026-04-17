using ImportService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImportService.Infrastructure.Persistence.Configurations;

public class ImportJobConfiguration : IEntityTypeConfiguration<ImportJobPersistenceModel>
{
    public void Configure(EntityTypeBuilder<ImportJobPersistenceModel> builder)
    {
        builder.ToTable("import_jobs");
        builder.HasKey(j => j.Id);

        builder.Property(j => j.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(j => j.FileName).HasColumnName("file_name").HasMaxLength(500).IsRequired();
        builder.Property(j => j.EntityType).HasColumnName("entity_type").HasMaxLength(50).IsRequired();
        builder.Property(j => j.Source).HasColumnName("source").HasMaxLength(50).IsRequired();
        builder.Property(j => j.ConflictMode).HasColumnName("conflict_mode").HasMaxLength(50).IsRequired();
        builder.Property(j => j.FailureMode).HasColumnName("failure_mode").HasMaxLength(50).IsRequired();
        builder.Property(j => j.Status).HasColumnName("status").HasMaxLength(50).IsRequired();
        builder.Property(j => j.AllOrNothing).HasColumnName("all_or_nothing").IsRequired();
        builder.Property(j => j.TotalRows).HasColumnName("total_rows").IsRequired();
        builder.Property(j => j.SucceededRows).HasColumnName("succeeded_rows").IsRequired();
        builder.Property(j => j.FailedRows).HasColumnName("failed_rows").IsRequired();
        builder.Property(j => j.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(j => j.CompletedAt).HasColumnName("completed_at");

        builder.HasIndex(j => j.Status).HasDatabaseName("ix_import_jobs_status");
    }
}
