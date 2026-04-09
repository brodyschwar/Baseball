using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SeasonService.Infrastructure.Persistence.PersistenceModels;

namespace SeasonService.Infrastructure.Persistence.Configurations;

public class SeasonConfiguration : IEntityTypeConfiguration<SeasonPersistenceModel>
{
    public void Configure(EntityTypeBuilder<SeasonPersistenceModel> builder)
    {
        builder.ToTable("seasons");
        builder.HasKey(s => new { s.LeagueId, s.Year });

        builder.Property(s => s.LeagueId).HasColumnName("league_id").IsRequired();
        builder.Property(s => s.Year).HasColumnName("year").IsRequired();

        builder.HasMany(s => s.TeamSeasons)
               .WithOne()
               .HasForeignKey(ts => new { ts.LeagueId, ts.Year })
               .OnDelete(DeleteBehavior.Cascade);
    }
}
