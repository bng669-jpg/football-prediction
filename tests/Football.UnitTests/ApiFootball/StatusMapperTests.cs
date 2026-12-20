using Football.Domain.Enums;
using Football.Infrastructure.ApiFootball.Mapping;

namespace Football.UnitTests.ApiFootball;

public class StatusMapperTests
{
    [Theory]
    [InlineData("NS",   MatchStatus.Scheduled)]
    [InlineData("TBD",  MatchStatus.Scheduled)]
    [InlineData("1H",   MatchStatus.Live)]
    [InlineData("HT",   MatchStatus.Live)]
    [InlineData("2H",   MatchStatus.Live)]
    [InlineData("ET",   MatchStatus.Live)]
    [InlineData("LIVE", MatchStatus.Live)]
    [InlineData("FT",   MatchStatus.Finished)]
    [InlineData("AET",  MatchStatus.Finished)]
    [InlineData("PEN",  MatchStatus.Finished)]
    [InlineData("AWD",  MatchStatus.Finished)]
    [InlineData("WO",   MatchStatus.Finished)]
    [InlineData("PST",  MatchStatus.Postponed)]
    [InlineData("CANC", MatchStatus.Cancelled)]
    [InlineData("ABD",  MatchStatus.Abandoned)]
    [InlineData("???",  MatchStatus.Unknown)]
    [InlineData("",     MatchStatus.Unknown)]
    public void Map_ReturnsExpectedStatus(string shortCode, MatchStatus expected)
    {
        Assert.Equal(expected, StatusMapper.Map(shortCode));
    }
}
