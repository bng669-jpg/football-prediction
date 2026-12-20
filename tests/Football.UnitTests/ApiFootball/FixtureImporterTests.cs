using System.Text.Json;
using Football.Domain.Enums;
using Football.Infrastructure.ApiFootball;
using Football.Infrastructure.ApiFootball.Dtos;
using Football.Infrastructure.ApiFootball.Importers;
using Football.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Football.UnitTests.ApiFootball;

public class FixtureImporterTests
{
    private static FootballDbContext CreateInMemoryContext()
    {
        var opts = new DbContextOptionsBuilder<FootballDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new FootballDbContext(opts);
    }

    private static ApiFootballEnvelope<FixtureDto> SinglePageEnvelope(params FixtureDto[] fixtures) =>
        new()
        {
            Results = fixtures.Length,
            Paging = new PagingDto { Current = 1, Total = 1 },
            Response = [.. fixtures],
            Errors = JsonDocument.Parse("{}").RootElement
        };

    private static FixtureDto MakeFixture(
        int id, int leagueId, int season,
        int homeId, int awayId,
        string status, int? homeGoals = null, int? awayGoals = null) => new()
    {
        Fixture = new FixtureInfoDto
        {
            Id = id,
            Date = DateTimeOffset.UtcNow.AddDays(-1),
            Status = new FixtureStatusDto { Short = status }
        },
        League = new FixtureLeagueDto
        {
            Id = leagueId, Name = "Test League", Country = "Testland",
            Season = season, Round = "Round 1"
        },
        Teams = new FixtureTeamsDto
        {
            Home = new FixtureTeamDto { Id = homeId, Name = "Home FC" },
            Away = new FixtureTeamDto { Id = awayId, Name = "Away FC" }
        },
        Goals = new FixtureGoalsDto { Home = homeGoals, Away = awayGoals }
    };

    [Fact]
    public async Task Import_CreatesLeagueSeasonTeamsAndMatch()
    {
        await using var ctx = CreateInMemoryContext();
        var client = new FakeApiFootballClient(SinglePageEnvelope(
            MakeFixture(1, 100, 2024, 10, 20, "FT", 2, 1)));

        var importer = new FixtureImporter(client, ctx, NullLogger<FixtureImporter>.Instance);
        var result = await importer.ImportAsync(100, 2024);

        Assert.Equal(1, result.Created);
        Assert.Equal(0, result.Failed);
        Assert.Equal(1, await ctx.Leagues.CountAsync());
        Assert.Equal(1, await ctx.Seasons.CountAsync());
        Assert.Equal(2, await ctx.Teams.CountAsync());
        var match = await ctx.Matches.SingleAsync();
        Assert.Equal(MatchStatus.Finished, match.Status);
        Assert.Equal(2, match.HomeScore);
        Assert.Equal(1, match.AwayScore);
    }

    [Fact]
    public async Task Import_IsIdempotent_SecondRunDoesNotDuplicate()
    {
        await using var ctx = CreateInMemoryContext();
        var fixture = MakeFixture(1, 100, 2024, 10, 20, "FT", 2, 1);
        var client = new FakeApiFootballClient(SinglePageEnvelope(fixture));

        var importer = new FixtureImporter(client, ctx, NullLogger<FixtureImporter>.Instance);
        await importer.ImportAsync(100, 2024);

        // Second run with same data
        client.Reset(SinglePageEnvelope(fixture));
        var result2 = await importer.ImportAsync(100, 2024);

        Assert.Equal(0, result2.Created);
        Assert.Equal(0, result2.Updated);
        Assert.Equal(1, result2.Skipped); // Finished match is skipped
        Assert.Equal(1, await ctx.Matches.CountAsync());
    }

    [Fact]
    public async Task Import_UpdatesNonFinishedMatch()
    {
        await using var ctx = CreateInMemoryContext();
        var scheduled = MakeFixture(1, 100, 2024, 10, 20, "NS");
        var client = new FakeApiFootballClient(SinglePageEnvelope(scheduled));

        var importer = new FixtureImporter(client, ctx, NullLogger<FixtureImporter>.Instance);
        await importer.ImportAsync(100, 2024);

        var finished = MakeFixture(1, 100, 2024, 10, 20, "FT", 3, 0);
        client.Reset(SinglePageEnvelope(finished));
        var result2 = await importer.ImportAsync(100, 2024);

        Assert.Equal(0, result2.Created);
        Assert.Equal(1, result2.Updated);
        var match = await ctx.Matches.SingleAsync();
        Assert.Equal(MatchStatus.Finished, match.Status);
        Assert.Equal(3, match.HomeScore);
    }

    [Fact]
    public async Task Import_SkipsFixtureWithoutDate()
    {
        await using var ctx = CreateInMemoryContext();
        var noDate = new FixtureDto
        {
            Fixture = new FixtureInfoDto { Id = 99, Date = null, Status = new FixtureStatusDto { Short = "NS" } },
            League = new FixtureLeagueDto { Id = 100, Name = "L", Country = "C", Season = 2024, Round = "1" },
            Teams = new FixtureTeamsDto
            {
                Home = new FixtureTeamDto { Id = 1, Name = "H" },
                Away = new FixtureTeamDto { Id = 2, Name = "A" }
            },
            Goals = new FixtureGoalsDto()
        };

        var client = new FakeApiFootballClient(SinglePageEnvelope(noDate));
        var importer = new FixtureImporter(client, ctx, NullLogger<FixtureImporter>.Instance);
        var result = await importer.ImportAsync(100, 2024);

        Assert.Equal(0, result.Created);
        Assert.Equal(1, result.Skipped);
    }

    [Fact]
    public async Task Import_HandlesPagination()
    {
        await using var ctx = CreateInMemoryContext();
        var page1 = new ApiFootballEnvelope<FixtureDto>
        {
            Results = 2, Paging = new PagingDto { Current = 1, Total = 2 },
            Response = [MakeFixture(1, 100, 2024, 10, 20, "FT", 1, 0)],
            Errors = JsonDocument.Parse("{}").RootElement
        };
        var page2 = new ApiFootballEnvelope<FixtureDto>
        {
            Results = 2, Paging = new PagingDto { Current = 2, Total = 2 },
            Response = [MakeFixture(2, 100, 2024, 30, 40, "NS")],
            Errors = JsonDocument.Parse("{}").RootElement
        };

        var client = new FakeApiFootballClient(page1, page2);
        var importer = new FixtureImporter(client, ctx, NullLogger<FixtureImporter>.Instance);
        var result = await importer.ImportAsync(100, 2024);

        Assert.Equal(2, result.Created);
        Assert.Equal(2, await ctx.Matches.CountAsync());
    }
}

// ── Fake client para unit tests ──────────────────────────────────────────────

file sealed class FakeApiFootballClient : IApiFootballClient
{
    private readonly Queue<ApiFootballEnvelope<FixtureDto>> _pages;

    public FakeApiFootballClient(params ApiFootballEnvelope<FixtureDto>[] pages)
    {
        _pages = new Queue<ApiFootballEnvelope<FixtureDto>>(pages);
    }

    public void Reset(params ApiFootballEnvelope<FixtureDto>[] pages)
    {
        _pages.Clear();
        foreach (var p in pages) _pages.Enqueue(p);
    }

    public Task<ApiFootballEnvelope<FixtureDto>> GetFixturesAsync(
        int leagueId, int season, int page = 1, CancellationToken ct = default) =>
        Task.FromResult(_pages.Count > 0 ? _pages.Dequeue() : new ApiFootballEnvelope<FixtureDto>());
}
