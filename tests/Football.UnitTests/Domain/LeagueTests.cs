using Football.Domain.Entities;

namespace Football.UnitTests.Domain;

public class LeagueTests
{
    [Theory]
    [InlineData("", "Mexico")]
    [InlineData("   ", "Mexico")]
    [InlineData("Liga MX", "")]
    [InlineData("Liga MX", "   ")]
    public void Create_WithBlankNameOrCountry_Throws(string name, string country)
    {
        Assert.Throws<ArgumentException>(() => League.Create(1, name, country));
    }

    [Fact]
    public void Create_ValidLeague_SetsProperties()
    {
        var league = League.Create(262, "Liga MX", "Mexico");
        Assert.Equal(262, league.ExternalId);
        Assert.Equal("Liga MX", league.Name);
        Assert.Equal("Mexico", league.Country);
        Assert.Empty(league.Seasons);
    }
}
