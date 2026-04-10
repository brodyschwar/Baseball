using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SeasonService.Infrastructure.Persistence.PersistenceModels;

namespace SeasonService.Infrastructure.Persistence.Configurations;

public class TeamSeasonConfiguration : IEntityTypeConfiguration<TeamSeasonPersistenceModel>
{
    public void Configure(EntityTypeBuilder<TeamSeasonPersistenceModel> builder)
    {
        builder.ToTable("team_seasons");
        builder.HasKey(ts => new { ts.TeamId, ts.LeagueId, ts.Year });

        builder.Property(ts => ts.TeamId).HasColumnName("team_id").IsRequired();
        builder.Property(ts => ts.LeagueId).HasColumnName("league_id").IsRequired();
        builder.Property(ts => ts.Year).HasColumnName("year").IsRequired();
        builder.Property(ts => ts.DivisionId).HasColumnName("division_id").IsRequired();
        builder.Property(ts => ts.ConferenceId).HasColumnName("conference_id").IsRequired();

        // FK to seasons(league_id, year). The principal side is also configured in
        // SeasonConfiguration.HasMany — EF merges them via the shared navigation property.
        builder.HasOne<SeasonPersistenceModel>()
               .WithMany(s => s.TeamSeasons)
               .HasForeignKey(ts => new { ts.LeagueId, ts.Year })
               .OnDelete(DeleteBehavior.Cascade);
    }
}
