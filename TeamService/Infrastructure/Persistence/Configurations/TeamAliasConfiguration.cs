using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeamService.Infrastructure.Persistence.PersistenceModels;

namespace TeamService.Infrastructure.Persistence.Configurations;

public class TeamAliasConfiguration : IEntityTypeConfiguration<TeamAliasPersistenceModel>
{
    public void Configure(EntityTypeBuilder<TeamAliasPersistenceModel> builder)
    {
        builder.ToTable("team_aliases");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(a => a.TeamId).HasColumnName("team_id");
        builder.Property(a => a.Value).HasColumnName("value").HasMaxLength(256).IsRequired();
        builder.Property(a => a.NormalizedValue).HasColumnName("normalized_value").HasMaxLength(256).IsRequired();
        builder.Property(a => a.Source).HasColumnName("source").HasMaxLength(128);
        builder.Property(a => a.IsPrimary).HasColumnName("is_primary").IsRequired();

        builder.HasIndex(a => new { a.TeamId, a.NormalizedValue })
               .IsUnique()
               .HasDatabaseName("ux_team_aliases_team_normalized");

        // The pg_trgm GIN index on (normalized_value) is created in a raw-SQL
        // migration step, since EF Core does not natively support gin_trgm_ops.
    }
}
