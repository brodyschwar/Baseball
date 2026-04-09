using LeagueService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeagueService.Infrastructure.Persistence.Configurations;

public class LeagueExternalIdConfiguration : IEntityTypeConfiguration<LeagueExternalIdPersistenceModel>
{
    public void Configure(EntityTypeBuilder<LeagueExternalIdPersistenceModel> builder)
    {
        builder.ToTable("league_external_ids");
        // (LeagueId, Source) is the local PK — at most one id per source per league.
        builder.HasKey(e => new { e.LeagueId, e.Source });

        builder.Property(e => e.LeagueId).HasColumnName("league_id");
        builder.Property(e => e.Source).HasColumnName("source");
        builder.Property(e => e.Value).HasColumnName("value").HasMaxLength(64).IsRequired();

        // Global uniqueness on (Source, Value) — one external id maps to one league.
        builder.HasIndex(e => new { e.Source, e.Value })
               .IsUnique()
               .HasDatabaseName("ux_league_external_ids_source_value");

        builder.HasIndex(e => e.LeagueId)
               .HasDatabaseName("ix_league_external_ids_league_id");
    }
}
