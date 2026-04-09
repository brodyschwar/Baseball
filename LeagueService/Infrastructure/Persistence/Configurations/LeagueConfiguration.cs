using LeagueService.Infrastructure.Persistence.PersistenceModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LeagueService.Infrastructure.Persistence.Configurations;

public class LeagueConfiguration : IEntityTypeConfiguration<LeaguePersistenceModel>
{
    public void Configure(EntityTypeBuilder<LeaguePersistenceModel> builder)
    {
        builder.ToTable("leagues");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.Id).HasColumnName("id");
        builder.Property(l => l.Name).HasColumnName("name").HasMaxLength(128).IsRequired();
        builder.Property(l => l.Abbreviation).HasColumnName("abbreviation").HasMaxLength(16).IsRequired();

        builder.HasIndex(l => l.Abbreviation)
               .IsUnique()
               .HasDatabaseName("ux_leagues_abbreviation");

        builder.HasMany(l => l.Structures)
               .WithOne()
               .HasForeignKey(s => s.LeagueId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(l => l.ExternalIds)
               .WithOne()
               .HasForeignKey(e => e.LeagueId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
