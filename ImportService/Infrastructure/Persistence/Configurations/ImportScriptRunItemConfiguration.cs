using ImportService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImportService.Infrastructure.Persistence.Configurations;

public class ImportScriptRunItemConfiguration : IEntityTypeConfiguration<ImportScriptRunItemPersistenceModel>
{
    public void Configure(EntityTypeBuilder<ImportScriptRunItemPersistenceModel> builder)
    {
        builder.ToTable("import_script_run_items");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(i => i.RunId).HasColumnName("run_id").IsRequired();
        builder.Property(i => i.StepIndex).HasColumnName("step_index").IsRequired();
        builder.Property(i => i.ExternalId).HasColumnName("external_id");
        builder.Property(i => i.Succeeded).HasColumnName("succeeded").IsRequired();
        builder.Property(i => i.ErrorMessage).HasColumnName("error_message");
        builder.Property(i => i.OccurredAt).HasColumnName("occurred_at").IsRequired();

        // FK to import_script_runs with cascade delete.
        builder.HasOne<ImportScriptRunPersistenceModel>()
            .WithMany()
            .HasForeignKey(i => i.RunId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        // Primary read path: filtered status queries ordered by time.
        builder.HasIndex(i => new { i.RunId, i.Succeeded, i.OccurredAt })
            .HasDatabaseName("ix_import_script_run_items_run_id_succeeded_occurred_at");

        // Step-scoped drilldown.
        builder.HasIndex(i => new { i.RunId, i.StepIndex })
            .HasDatabaseName("ix_import_script_run_items_run_id_step_index");
    }
}
