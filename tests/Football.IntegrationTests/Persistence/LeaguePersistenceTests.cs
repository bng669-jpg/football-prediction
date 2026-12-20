using Football.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Football.IntegrationTests.Persistence;

public class LeaguePersistenceTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _fixture;

    public LeaguePersistenceTests(PostgresFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task CanInsertAndQueryLeague()
    {
        await using var ctx = _fixture.CreateContext();
        var league = League.Create(262, "Liga MX", "Mexico");
        ctx.Leagues.Add(league);
        await ctx.SaveChangesAsync();

        var loaded = await ctx.Leagues.SingleAsync(l => l.ExternalId == 262);
        Assert.Equal("Liga MX", loaded.Name);
        Assert.Equal("Mexico", loaded.Country);
    }

    [Fact]
    public async Task DuplicateExternalId_ThrowsOnSave()
    {
        await using var ctx = _fixture.CreateContext();
        ctx.Leagues.Add(League.Create(999, "League A", "Country A"));
        ctx.Leagues.Add(League.Create(999, "League B", "Country B"));
        await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
    }

    [Fact]
    public async Task CanInsertSeasonWithUniqueConstraint()
    {
        await using var ctx = _fixture.CreateContext();
        var league = League.Create(100, "Premier League", "England");
        ctx.Leagues.Add(league);
        await ctx.SaveChangesAsync();

        var season = Season.Create(league.Id, 2024, isCurrent: true);
        ctx.Seasons.Add(season);
        await ctx.SaveChangesAsync();

        // Duplicate (leagueId, year) must fail
        ctx.Seasons.Add(Season.Create(league.Id, 2024));
        await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
    }
}
