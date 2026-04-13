using LeagueService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeagueService.Infrastructure.Persistence.Configurations;

public class DivisionConfiguration : IEntityTypeConfiguration<DivisionPersistenceModel>
{
    public void Configure(EntityTypeBuilder<DivisionPersistenceModel> builder)
    {
        builder.ToTable("divisions");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(d => d.ConferenceId).HasColumnName("conference_id");
        builder.Property(d => d.StructureId).HasColumnName("structure_id");
        builder.Property(d => d.LeagueId).HasColumnName("league_id");
        builder.Property(d => d.Name).HasColumnName("name").HasMaxLength(128).IsRequired();

        // Supports bulk load when reconstructing the league aggregate.
        builder.HasIndex(d => d.LeagueId)
               .HasDatabaseName("ix_divisions_league_id");

        // Supports GetDivisionById cross-conference lookup.
        builder.HasIndex(d => d.ConferenceId)
               .HasDatabaseName("ix_divisions_conference_id");
    }
}
