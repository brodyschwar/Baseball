using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StadiumService.Infrastructure.Persistence.PersistenceModels;

namespace StadiumService.Infrastructure.Persistence.Configurations;

public class StadiumExternalIdConfiguration : IEntityTypeConfiguration<StadiumExternalIdPersistenceModel>
{
    public void Configure(EntityTypeBuilder<StadiumExternalIdPersistenceModel> builder)
    {
        builder.ToTable("stadium_external_ids");
        // (StadiumId, Source) compound PK — at most one id per source per stadium.
        builder.HasKey(e => new { e.StadiumId, e.Source });

        builder.Property(e => e.StadiumId).HasColumnName("stadium_id");
        builder.Property(e => e.Source).HasColumnName("source");
        builder.Property(e => e.Value).HasColumnName("value").HasMaxLength(64).IsRequired();

        // Global cross-stadium uniqueness: one external id maps to exactly one stadium.
        // This is the primary index for GetStadiumByExternalId lookups.
        builder.HasIndex(e => new { e.Source, e.Value })
               .IsUnique()
               .HasDatabaseName("ux_stadium_external_ids_source_value");
    }
}
