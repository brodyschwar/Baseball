using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeamService.Infrastructure.Persistence.PersistenceModels;

namespace TeamService.Infrastructure.Persistence.Configurations;

public class TeamIdentityPeriodConfiguration : IEntityTypeConfiguration<TeamIdentityPeriodPersistenceModel>
{
    public void Configure(EntityTypeBuilder<TeamIdentityPeriodPersistenceModel> builder)
    {
        builder.ToTable("team_identity_periods");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(p => p.TeamId).HasColumnName("team_id");
        builder.Property(p => p.City).HasColumnName("city").HasMaxLength(128);
        builder.Property(p => p.Nickname).HasColumnName("nickname").HasMaxLength(128).IsRequired();
        builder.Property(p => p.Abbreviation).HasColumnName("abbreviation").HasMaxLength(8).IsRequired();
        builder.Property(p => p.ChangeReason).HasColumnName("change_reason");
        builder.Property(p => p.EffectiveFrom).HasColumnName("effective_from").IsRequired();
        builder.Property(p => p.EffectiveTo).HasColumnName("effective_to");

        // Range scan for GetTeamIdentityOn — covers historical date lookups.
        builder.HasIndex(p => new { p.TeamId, p.EffectiveFrom })
               .HasDatabaseName("ix_team_identity_periods_team_effective_from");

        // Partial index for current-identity lookups (the hot read path).
        builder.HasIndex(p => p.TeamId)
               .HasFilter("effective_to IS NULL")
               .HasDatabaseName("ix_team_identity_periods_team_open");
    }
}
