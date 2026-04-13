using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PlayerService.Infrastructure.Persistence.PersistenceModels;

namespace PlayerService.Infrastructure.Persistence.Configurations;

public class PlayerAliasConfiguration : IEntityTypeConfiguration<PlayerAliasPersistenceModel>
{
    public void Configure(EntityTypeBuilder<PlayerAliasPersistenceModel> builder)
    {
        builder.ToTable("player_aliases");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(a => a.PlayerId).HasColumnName("player_id");
        builder.Property(a => a.Value).HasColumnName("value").HasMaxLength(256).IsRequired();
        builder.Property(a => a.NormalizedValue).HasColumnName("normalized_value").HasMaxLength(256).IsRequired();
        builder.Property(a => a.Source).HasColumnName("source").HasMaxLength(128);
        builder.Property(a => a.IsPrimary).HasColumnName("is_primary").IsRequired();

        builder.HasIndex(a => new { a.PlayerId, a.NormalizedValue })
               .IsUnique()
               .HasDatabaseName("ux_player_aliases_player_normalized");

        // The pg_trgm GIN index on (normalized_value) is created in a raw-SQL
        // migration step, since EF Core does not natively support gin_trgm_ops.
    }
}
