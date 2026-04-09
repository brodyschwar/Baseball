using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SeasonService.Infrastructure.Persistence.PersistenceModels;

namespace SeasonService.Infrastructure.Persistence.Configurations;

public class ScheduledGameConfiguration : IEntityTypeConfiguration<ScheduledGamePersistenceModel>
{
    public void Configure(EntityTypeBuilder<ScheduledGamePersistenceModel> builder)
    {
        builder.ToTable("scheduled_games");
        builder.HasKey(g => g.Id);

        builder.Property(g => g.Id).HasColumnName("id");
        builder.Property(g => g.LeagueId).HasColumnName("league_id").IsRequired();
        builder.Property(g => g.Year).HasColumnName("year").IsRequired();
        builder.Property(g => g.HomeTeamId).HasColumnName("home_team_id").IsRequired();
        builder.Property(g => g.AwayTeamId).HasColumnName("away_team_id").IsRequired();
        builder.Property(g => g.StadiumId).HasColumnName("stadium_id").IsRequired();
        builder.Property(g => g.ScheduledAt).HasColumnName("scheduled_at").IsRequired();
        builder.Property(g => g.GameType).HasColumnName("game_type").IsRequired();
        builder.Property(g => g.Status).HasColumnName("status").IsRequired();

        // FK to seasons(league_id, year)
        builder.HasOne<SeasonPersistenceModel>()
               .WithMany()
               .HasForeignKey(g => new { g.LeagueId, g.Year })
               .OnDelete(DeleteBehavior.Cascade);

        // Primary season-schedule fan-out query (GetSeasonSchedule)
        builder.HasIndex(g => new { g.LeagueId, g.Year, g.GameType, g.Status })
               .HasDatabaseName("ix_scheduled_games_season");

        // GetTeamSchedule — home games
        builder.HasIndex(g => new { g.HomeTeamId, g.LeagueId, g.Year })
               .HasDatabaseName("ix_scheduled_games_home_team");

        // GetTeamSchedule — away games
        builder.HasIndex(g => new { g.AwayTeamId, g.LeagueId, g.Year })
               .HasDatabaseName("ix_scheduled_games_away_team");

        // Stadium audit / park-factor queries
        builder.HasIndex(g => g.StadiumId)
               .HasDatabaseName("ix_scheduled_games_stadium");

        // GetGamesOnDate — functional index on scheduled_at::date is added via raw SQL in the migration
        // because EF Core cannot express PostgreSQL cast expressions in HasIndex. The EF index below
        // is a plain (league_id, year, scheduled_at) fallback usable by EF tooling; the migration's
        // Up() method will drop it and replace it with the proper functional index.
        builder.HasIndex(g => new { g.LeagueId, g.Year, g.ScheduledAt })
               .HasDatabaseName("ix_scheduled_games_date");
    }
}
