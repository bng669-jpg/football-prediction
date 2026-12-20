using Football.Domain.Entities;
using Football.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Football.IntegrationTests.Persistence;

public class MatchPersistenceTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _fixture;

    public MatchPersistenceTests(PostgresFixture fixture) => _fixture = fixture;

    private async Task<(League league, Season season, Team home, Team away)> SeedAsync()
    {
        await using var ctx = _fixture.CreateContext();
        var league = League.Create(500, "LaLiga", "Spain");
        var home = Team.Create(1000, "Real Madrid", "Spain");
        var away = Team.Create(1001, "FC Barcelona", "Spain");
        ctx.Leagues.Add(league);
        ctx.Teams.AddRange(home, away);
        await ctx.SaveChangesAsync();

        var season = Season.Create(league.Id, 2024, isCurrent: true);
        ctx.Seasons.Add(season);
        await ctx.SaveChangesAsync();

        return (league, season, home, away);
    }

    [Fact]
    public async Task CanInsertAndQueryMatch()
    {
        var (_, season, home, away) = await SeedAsync();
        var kickoff = new DateTimeOffset(2025, 3, 1, 20, 0, 0, TimeSpan.Zero);

        await using var ctx = _fixture.CreateContext();
        var match = Match.Create(9000, season.Id, home.Id, away.Id, kickoff);
        ctx.Matches.Add(match);
        await ctx.SaveChangesAsync();

        var loaded = await ctx.Matches
            .Include(m => m.HomeTeam)
            .Include(m => m.AwayTeam)
            .SingleAsync(m => m.ExternalId == 9000);

        Assert.Equal("Real Madrid", loaded.HomeTeam.Name);
        Assert.Equal("FC Barcelona", loaded.AwayTeam.Name);
        Assert.Equal(MatchStatus.Scheduled, loaded.Status);
        Assert.Null(loaded.HomeScore);
    }

    [Fact]
    public async Task UpdateResult_PersistsFinishedStatus()
    {
        var (_, season, home, away) = await SeedAsync();

        await using var ctx = _fixture.CreateContext();
        var match = Match.Create(9001, season.Id, home.Id, away.Id, DateTimeOffset.UtcNow);
        ctx.Matches.Add(match);
        await ctx.SaveChangesAsync();

        match.UpdateResult(3, 1);
        await ctx.SaveChangesAsync();

        var loaded = await ctx.Matches.SingleAsync(m => m.ExternalId == 9001);
        Assert.Equal(MatchStatus.Finished, loaded.Status);
        Assert.Equal(3, loaded.HomeScore);
        Assert.Equal(1, loaded.AwayScore);
    }

    [Fact]
    public async Task DuplicateExternalId_ThrowsOnSave()
    {
        var (_, season, home, away) = await SeedAsync();

        await using var ctx = _fixture.CreateContext();
        ctx.Matches.Add(Match.Create(9002, season.Id, home.Id, away.Id, DateTimeOffset.UtcNow));
        ctx.Matches.Add(Match.Create(9002, season.Id, home.Id, away.Id, DateTimeOffset.UtcNow.AddDays(1)));
        await Assert.ThrowsAsync<DbUpdateException>(() => ctx.SaveChangesAsync());
    }
}
