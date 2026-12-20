using Football.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Football.Infrastructure.Persistence.Configurations;

internal sealed class LeagueConfiguration : IEntityTypeConfiguration<League>
{
    public void Configure(EntityTypeBuilder<League> builder)
    {
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Name).IsRequired().HasMaxLength(200);
        builder.Property(l => l.Country).IsRequired().HasMaxLength(100);
        builder.HasIndex(l => l.ExternalId).IsUnique();

        builder.HasMany(l => l.Seasons)
               .WithOne(s => s.League)
               .HasForeignKey(s => s.LeagueId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
