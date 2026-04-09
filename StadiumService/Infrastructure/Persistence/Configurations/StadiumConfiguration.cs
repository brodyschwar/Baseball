using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StadiumService.Infrastructure.Persistence.PersistenceModels;

namespace StadiumService.Infrastructure.Persistence.Configurations;

public class StadiumConfiguration : IEntityTypeConfiguration<StadiumPersistenceModel>
{
    public void Configure(EntityTypeBuilder<StadiumPersistenceModel> builder)
    {
        builder.ToTable("stadiums");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Id).HasColumnName("id");
        builder.Property(s => s.Name).HasColumnName("name").HasMaxLength(200).IsRequired();

        builder.Property(s => s.LocationCity).HasColumnName("location_city").HasMaxLength(128).IsRequired();
        builder.Property(s => s.LocationState).HasColumnName("location_state").HasMaxLength(128);
        builder.Property(s => s.LocationCountry).HasColumnName("location_country").HasMaxLength(128).IsRequired();

        builder.Property(s => s.OpenedOn).HasColumnName("opened_on").IsRequired();
        builder.Property(s => s.ClosedOn).HasColumnName("closed_on");
        builder.Property(s => s.Type).HasColumnName("type").IsRequired();
        builder.Property(s => s.Orientation).HasColumnName("orientation").IsRequired();
        builder.Property(s => s.PlayingSurface).HasColumnName("playing_surface").IsRequired();
        builder.Property(s => s.Elevation).HasColumnName("elevation").IsRequired();
        builder.Property(s => s.Capacity).HasColumnName("capacity");

        builder.Property(s => s.DimensionsLeftField).HasColumnName("dimensions_left_field");
        builder.Property(s => s.DimensionsLeftCenter).HasColumnName("dimensions_left_center");
        builder.Property(s => s.DimensionsCenter).HasColumnName("dimensions_center");
        builder.Property(s => s.DimensionsRightCenter).HasColumnName("dimensions_right_center");
        builder.Property(s => s.DimensionsRightField).HasColumnName("dimensions_right_field");

        // Partial index for the common active-stadium filter in GetAllStadiums.
        builder.HasIndex(s => s.Id)
               .HasDatabaseName("ix_stadiums_active")
               .HasFilter("closed_on IS NULL");

        // Defensive index for future date-range queries.
        builder.HasIndex(s => s.OpenedOn)
               .HasDatabaseName("ix_stadiums_opened_on");

        builder.HasMany(s => s.ExternalIds)
               .WithOne()
               .HasForeignKey(e => e.StadiumId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
