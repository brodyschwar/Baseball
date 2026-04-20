using ImportService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ImportService.Infrastructure.Persistence.Configurations;

public class ImportScriptRunConfiguration : IEntityTypeConfiguration<ImportScriptRunPersistenceModel>
{
    public void Configure(EntityTypeBuilder<ImportScriptRunPersistenceModel> builder)
    {
        builder.ToTable("import_script_runs");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(r => r.ScriptId).HasColumnName("script_id").HasMaxLength(100).IsRequired();
        builder.Property(r => r.ScriptName).HasColumnName("script_name").HasMaxLength(200).IsRequired();
        builder.Property(r => r.ParametersJson).HasColumnName("parameters_json").HasColumnType("jsonb").IsRequired();
        builder.Property(r => r.ConflictMode).HasColumnName("conflict_mode").HasMaxLength(50).IsRequired();
        builder.Property(r => r.FailureMode).HasColumnName("failure_mode").HasMaxLength(50).IsRequired();
        builder.Property(r => r.Status).HasColumnName("status").HasMaxLength(50).IsRequired();
        builder.Property(r => r.TotalItems).HasColumnName("total_items");
        builder.Property(r => r.ProcessedItems).HasColumnName("processed_items").IsRequired();
        builder.Property(r => r.SucceededItems).HasColumnName("succeeded_items").IsRequired();
        builder.Property(r => r.FailedItems).HasColumnName("failed_items").IsRequired();
        builder.Property(r => r.CurrentStepIndex).HasColumnName("current_step_index").IsRequired();
        builder.Property(r => r.StepResultsJson).HasColumnName("step_results_json").HasColumnType("jsonb").IsRequired();
        builder.Property(r => r.ErrorMessage).HasColumnName("error_message");
        builder.Property(r => r.Summary).HasColumnName("summary");
        builder.Property(r => r.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(r => r.StartedAt).HasColumnName("started_at");
        builder.Property(r => r.CompletedAt).HasColumnName("completed_at");
        builder.Property(r => r.ItemsClearedAt).HasColumnName("items_cleared_at");

        // Script runner polling: oldest pending run
        builder.HasIndex(r => new { r.Status, r.CreatedAt })
            .HasDatabaseName("ix_import_script_runs_status_created_at");

        // List runs by script, newest first
        builder.HasIndex(r => new { r.ScriptId, r.CreatedAt })
            .IsDescending(false, true)
            .HasDatabaseName("ix_import_script_runs_script_id_created_at");
    }
}
