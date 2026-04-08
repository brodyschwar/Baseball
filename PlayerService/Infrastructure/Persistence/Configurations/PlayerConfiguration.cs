using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PlayerService.Infrastructure.Persistence.PersistenceModels;

namespace PlayerService.Infrastructure.Persistence.Configurations;

public class PlayerConfiguration : IEntityTypeConfiguration<PlayerPersistenceModel>
{
    public void Configure(EntityTypeBuilder<PlayerPersistenceModel> builder)
    {
        builder.ToTable("players");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id).HasColumnName("id");
        builder.Property(p => p.FirstName).HasColumnName("first_name").HasMaxLength(128).IsRequired();
        builder.Property(p => p.MiddleName).HasColumnName("middle_name").HasMaxLength(128);
        builder.Property(p => p.LastName).HasColumnName("last_name").HasMaxLength(128).IsRequired();
        builder.Property(p => p.Suffix).HasColumnName("suffix").HasMaxLength(128);

        builder.Property(p => p.DateOfBirth).HasColumnName("date_of_birth").IsRequired();

        builder.Property(p => p.BirthCity).HasColumnName("birth_city").HasMaxLength(128).IsRequired();
        builder.Property(p => p.BirthRegion).HasColumnName("birth_region").HasMaxLength(128);
        builder.Property(p => p.BirthCountry).HasColumnName("birth_country").HasMaxLength(128).IsRequired();

        builder.Property(p => p.HeightInches).HasColumnName("height_inches");
        builder.Property(p => p.BattingHandedness).HasColumnName("batting_handedness").IsRequired();
        builder.Property(p => p.ThrowingHandedness).HasColumnName("throwing_handedness").IsRequired();
        builder.Property(p => p.DebutDate).HasColumnName("debut_date");

        builder.HasIndex(p => p.DateOfBirth).HasDatabaseName("ix_players_date_of_birth");

        builder.HasMany(p => p.Aliases)
               .WithOne()
               .HasForeignKey(a => a.PlayerId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(p => p.StatusPeriods)
               .WithOne()
               .HasForeignKey(s => s.PlayerId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(p => p.ExternalIds)
               .WithOne()
               .HasForeignKey(e => e.PlayerId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
