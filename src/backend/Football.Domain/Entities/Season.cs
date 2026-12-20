namespace Football.Domain.Entities;

public class Season
{
    private Season() { }

    public Guid Id { get; private set; }
    public Guid LeagueId { get; private set; }
    public League League { get; private set; } = null!;
    public int Year { get; private set; }
    public bool IsCurrent { get; private set; }

    public static Season Create(Guid leagueId, int year, bool isCurrent = false)
    {
        if (leagueId == Guid.Empty)
            throw new ArgumentException("LeagueId cannot be empty.", nameof(leagueId));
        if (year < 1900 || year > 2200)
            throw new ArgumentOutOfRangeException(nameof(year), "Year must be between 1900 and 2200.");
        return new Season
        {
            Id = Guid.NewGuid(),
            LeagueId = leagueId,
            Year = year,
            IsCurrent = isCurrent
        };
    }

    public void SetCurrent(bool isCurrent) => IsCurrent = isCurrent;
}
