using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeamService.Infrastructure.Persistence.PersistenceModels;

namespace TeamService.Infrastructure.Persistence.Configurations;

public class TeamConfiguration : IEntityTypeConfiguration<TeamPersistenceModel>
{
    public void Configure(EntityTypeBuilder<TeamPersistenceModel> builder)
    {
        builder.ToTable("teams");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("id");

        builder.HasMany(t => t.IdentityPeriods)
               .WithOne()
               .HasForeignKey(p => p.TeamId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(t => t.Aliases)
               .WithOne()
               .HasForeignKey(a => a.TeamId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(t => t.ExternalIds)
               .WithOne()
               .HasForeignKey(e => e.TeamId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
