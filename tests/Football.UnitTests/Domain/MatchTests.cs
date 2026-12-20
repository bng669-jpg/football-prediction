using Football.Domain.Entities;
using Football.Domain.Enums;

namespace Football.UnitTests.Domain;

public class MatchTests
{
    private static readonly Guid SeasonId = Guid.NewGuid();
    private static readonly Guid HomeId = Guid.NewGuid();
    private static readonly Guid AwayId = Guid.NewGuid();
    private static readonly DateTimeOffset Kickoff = DateTimeOffset.UtcNow.AddDays(1);

    [Fact]
    public void Create_WithSameHomeAndAwayTeam_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            Match.Create(1, SeasonId, HomeId, HomeId, Kickoff));
    }

    [Fact]
    public void Create_WithEmptySeasonId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            Match.Create(1, Guid.Empty, HomeId, AwayId, Kickoff));
    }

    [Fact]
    public void Create_WithEmptyHomeTeamId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            Match.Create(1, SeasonId, Guid.Empty, AwayId, Kickoff));
    }

    [Fact]
    public void Create_ValidMatch_SetsScheduledStatus()
    {
        var match = Match.Create(1, SeasonId, HomeId, AwayId, Kickoff);
        Assert.Equal(MatchStatus.Scheduled, match.Status);
        Assert.Null(match.HomeScore);
        Assert.Null(match.AwayScore);
    }

    [Fact]
    public void Create_KickoffIsStoredInUtc()
    {
        var local = new DateTimeOffset(2025, 6, 1, 20, 0, 0, TimeSpan.FromHours(-6));
        var match = Match.Create(1, SeasonId, HomeId, AwayId, local);
        Assert.Equal(DateTimeKind.Utc, match.Kickoff.UtcDateTime.Kind);
    }

    [Fact]
    public void UpdateResult_WithNegativeScore_Throws()
    {
        var match = Match.Create(1, SeasonId, HomeId, AwayId, Kickoff);
        Assert.Throws<ArgumentException>(() => match.UpdateResult(-1, 0));
        Assert.Throws<ArgumentException>(() => match.UpdateResult(0, -1));
    }

    [Fact]
    public void UpdateResult_SetsFinishedStatus()
    {
        var match = Match.Create(1, SeasonId, HomeId, AwayId, Kickoff);
        match.UpdateResult(2, 1);
        Assert.Equal(MatchStatus.Finished, match.Status);
        Assert.Equal(2, match.HomeScore);
        Assert.Equal(1, match.AwayScore);
    }

    [Fact]
    public void UpdateResult_WhenAlreadyFinished_DoesNotOverwrite()
    {
        var match = Match.Create(1, SeasonId, HomeId, AwayId, Kickoff);
        match.UpdateResult(2, 1);
        match.UpdateResult(0, 0); // Simulates a later partial response
        Assert.Equal(2, match.HomeScore);
        Assert.Equal(1, match.AwayScore);
    }

    [Fact]
    public void UpdateStatus_WhenFinished_DoesNotRevert()
    {
        var match = Match.Create(1, SeasonId, HomeId, AwayId, Kickoff);
        match.UpdateResult(1, 0);
        match.UpdateStatus(MatchStatus.Live); // Should be ignored
        Assert.Equal(MatchStatus.Finished, match.Status);
    }
}
