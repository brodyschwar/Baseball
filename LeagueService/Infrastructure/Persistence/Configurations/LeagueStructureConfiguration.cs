using LeagueService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeagueService.Infrastructure.Persistence.Configurations;

public class LeagueStructureConfiguration : IEntityTypeConfiguration<LeagueStructurePersistenceModel>
{
    public void Configure(EntityTypeBuilder<LeagueStructurePersistenceModel> builder)
    {
        builder.ToTable("league_structures");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(s => s.LeagueId).HasColumnName("league_id");
        builder.Property(s => s.EffectiveFrom).HasColumnName("effective_from").IsRequired();
        builder.Property(s => s.EffectiveTo).HasColumnName("effective_to");

        // Compound index for range scans when querying by date.
        builder.HasIndex(s => new { s.LeagueId, s.EffectiveFrom })
               .HasDatabaseName("ix_league_structures_league_effective_from");

        // Partial index: fast "current active structure" lookup (the common case).
        builder.HasIndex(s => s.LeagueId)
               .HasFilter("effective_to IS NULL")
               .HasDatabaseName("ix_league_structures_league_open");

        builder.HasMany(s => s.Conferences)
               .WithOne()
               .HasForeignKey(c => c.StructureId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
