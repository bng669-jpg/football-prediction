using Football.Domain.Entities;

namespace Football.UnitTests.Domain;

public class SeasonTests
{
    [Theory]
    [InlineData(1899)]
    [InlineData(2201)]
    public void Create_WithInvalidYear_Throws(int year)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            Season.Create(Guid.NewGuid(), year));
    }

    [Fact]
    public void Create_WithEmptyLeagueId_Throws()
    {
        Assert.Throws<ArgumentException>(() =>
            Season.Create(Guid.Empty, 2024));
    }

    [Fact]
    public void Create_ValidSeason_IsNotCurrentByDefault()
    {
        var season = Season.Create(Guid.NewGuid(), 2024);
        Assert.False(season.IsCurrent);
        Assert.Equal(2024, season.Year);
    }

    [Fact]
    public void SetCurrent_UpdatesFlag()
    {
        var season = Season.Create(Guid.NewGuid(), 2024);
        season.SetCurrent(true);
        Assert.True(season.IsCurrent);
    }
}
