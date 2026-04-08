using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PlayerService.Infrastructure.Persistence.PersistenceModels;

namespace PlayerService.Infrastructure.Persistence.Configurations;

public class PlayerExternalIdConfiguration : IEntityTypeConfiguration<PlayerExternalIdPersistenceModel>
{
    public void Configure(EntityTypeBuilder<PlayerExternalIdPersistenceModel> builder)
    {
        builder.ToTable("player_external_ids");
        // (PlayerId, Source) is the local PK — at most one id per source per player.
        builder.HasKey(e => new { e.PlayerId, e.Source });

        builder.Property(e => e.PlayerId).HasColumnName("player_id");
        builder.Property(e => e.Source).HasColumnName("source");
        builder.Property(e => e.Value).HasColumnName("value").HasMaxLength(64).IsRequired();

        // Global uniqueness on (Source, Value) — one external id maps to one player.
        builder.HasIndex(e => new { e.Source, e.Value })
               .IsUnique()
               .HasDatabaseName("ux_player_external_ids_source_value");
    }
}
