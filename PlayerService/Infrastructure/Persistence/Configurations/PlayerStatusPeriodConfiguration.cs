using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PlayerService.Infrastructure.Persistence.PersistenceModels;

namespace PlayerService.Infrastructure.Persistence.Configurations;

public class PlayerStatusPeriodConfiguration : IEntityTypeConfiguration<PlayerStatusPeriodPersistenceModel>
{
    public void Configure(EntityTypeBuilder<PlayerStatusPeriodPersistenceModel> builder)
    {
        builder.ToTable("player_status_periods");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(s => s.PlayerId).HasColumnName("player_id");
        builder.Property(s => s.Status).HasColumnName("status").IsRequired();
        builder.Property(s => s.EffectiveFrom).HasColumnName("effective_from").IsRequired();
        builder.Property(s => s.EffectiveTo).HasColumnName("effective_to");

        builder.HasIndex(s => new { s.PlayerId, s.EffectiveFrom })
               .HasDatabaseName("ix_player_status_periods_player_effective_from");
    }
}
