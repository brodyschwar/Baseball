using LeagueService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeagueService.Infrastructure.Persistence.Configurations;

public class ConferenceConfiguration : IEntityTypeConfiguration<ConferencePersistenceModel>
{
    public void Configure(EntityTypeBuilder<ConferencePersistenceModel> builder)
    {
        builder.ToTable("conferences");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(c => c.StructureId).HasColumnName("structure_id");
        builder.Property(c => c.LeagueId).HasColumnName("league_id");
        builder.Property(c => c.Name).HasColumnName("name").HasMaxLength(128).IsRequired();

        builder.HasIndex(c => c.LeagueId)
               .HasDatabaseName("ix_conferences_league_id");

        builder.HasMany(c => c.Divisions)
               .WithOne()
               .HasForeignKey(d => d.ConferenceId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
