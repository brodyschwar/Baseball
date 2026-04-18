using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StadiumService.Infrastructure.Persistence.PersistenceModels;

namespace StadiumService.Infrastructure.Persistence.Configurations;

public class StadiumAttributesPeriodConfiguration : IEntityTypeConfiguration<StadiumAttributesPeriodPersistenceModel>
{
    public void Configure(EntityTypeBuilder<StadiumAttributesPeriodPersistenceModel> builder)
    {
        builder.ToTable("stadium_attribute_periods");
        builder.HasKey(p => p.Id);

        // App-generated GUID: tell EF never to auto-generate the PK value.
        builder.Property(p => p.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(p => p.StadiumId).HasColumnName("stadium_id").IsRequired();

        builder.Property(p => p.PlayingSurface).HasColumnName("playing_surface").IsRequired();
        builder.Property(p => p.RoofType).HasColumnName("roof_type").IsRequired();
        builder.Property(p => p.Capacity).HasColumnName("capacity");

        builder.Property(p => p.DimensionsLeftField).HasColumnName("dimensions_left_field");
        builder.Property(p => p.DimensionsLeftCenter).HasColumnName("dimensions_left_center");
        builder.Property(p => p.DimensionsCenter).HasColumnName("dimensions_center");
        builder.Property(p => p.DimensionsRightCenter).HasColumnName("dimensions_right_center");
        builder.Property(p => p.DimensionsRightField).HasColumnName("dimensions_right_field");

        builder.Property(p => p.EffectiveFrom).HasColumnName("effective_from").IsRequired();
        builder.Property(p => p.EffectiveTo).HasColumnName("effective_to");

        // Unique: no two periods for the same stadium can start on the same date.
        builder.HasIndex(p => new { p.StadiumId, p.EffectiveFrom })
               .IsUnique()
               .HasDatabaseName("ix_stadium_attribute_periods_stadium_effective_from");
    }
}
