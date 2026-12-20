using Football.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Football.Infrastructure.Persistence.Configurations;

internal sealed class SeasonConfiguration : IEntityTypeConfiguration<Season>
{
    public void Configure(EntityTypeBuilder<Season> builder)
    {
        builder.HasKey(s => s.Id);

        // Unique per league+year. Liga MX may need a more specific key (see P-003 in decisions.md).
        builder.HasIndex(s => new { s.LeagueId, s.Year }).IsUnique();
    }
}
