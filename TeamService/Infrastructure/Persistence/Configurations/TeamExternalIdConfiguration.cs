using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeamService.Infrastructure.Persistence.PersistenceModels;

namespace TeamService.Infrastructure.Persistence.Configurations;

public class TeamExternalIdConfiguration : IEntityTypeConfiguration<TeamExternalIdPersistenceModel>
{
    public void Configure(EntityTypeBuilder<TeamExternalIdPersistenceModel> builder)
    {
        builder.ToTable("team_external_ids");
        // (TeamId, Source) is the local PK — at most one id per source per team.
        builder.HasKey(e => new { e.TeamId, e.Source });

        builder.Property(e => e.TeamId).HasColumnName("team_id");
        builder.Property(e => e.Source).HasColumnName("source");
        builder.Property(e => e.Value).HasColumnName("value").HasMaxLength(64).IsRequired();

        // Global uniqueness on (Source, Value) — one external id maps to one team.
        builder.HasIndex(e => new { e.Source, e.Value })
               .IsUnique()
               .HasDatabaseName("ux_team_external_ids_source_value");
    }
}
