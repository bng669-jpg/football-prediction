using Football.Domain.Enums;

namespace Football.Domain.Entities;

public class Match
{
    private Match() { }

    public Guid Id { get; private set; }
    public int ExternalId { get; private set; }
    public Guid SeasonId { get; private set; }
    public Season Season { get; private set; } = null!;
    public Guid HomeTeamId { get; private set; }
    public Team HomeTeam { get; private set; } = null!;
    public Guid AwayTeamId { get; private set; }
    public Team AwayTeam { get; private set; } = null!;
    public DateTimeOffset Kickoff { get; private set; }
    public int? HomeScore { get; private set; }
    public int? AwayScore { get; private set; }
    public MatchStatus Status { get; private set; }

    public static Match Create(
        int externalId,
        Guid seasonId,
        Guid homeTeamId,
        Guid awayTeamId,
        DateTimeOffset kickoff,
        MatchStatus status = MatchStatus.Scheduled)
    {
        if (seasonId == Guid.Empty)
            throw new ArgumentException("SeasonId cannot be empty.", nameof(seasonId));
        if (homeTeamId == Guid.Empty)
            throw new ArgumentException("HomeTeamId cannot be empty.", nameof(homeTeamId));
        if (awayTeamId == Guid.Empty)
            throw new ArgumentException("AwayTeamId cannot be empty.", nameof(awayTeamId));
        if (homeTeamId == awayTeamId)
            throw new ArgumentException("Home and away teams must be different.");

        return new Match
        {
            Id = Guid.NewGuid(),
            ExternalId = externalId,
            SeasonId = seasonId,
            HomeTeamId = homeTeamId,
            AwayTeamId = awayTeamId,
            Kickoff = kickoff.ToUniversalTime(),
            Status = status
        };
    }

    public void UpdateResult(int homeScore, int awayScore)
    {
        if (homeScore < 0 || awayScore < 0)
            throw new ArgumentException("Scores cannot be negative.");

        // Never overwrite a finished result with incomplete data from a later response.
        if (Status == MatchStatus.Finished)
            return;

        HomeScore = homeScore;
        AwayScore = awayScore;
        Status = MatchStatus.Finished;
    }

    public void UpdateStatus(MatchStatus status)
    {
        // Once a match is Finished, its status is immutable.
        if (Status == MatchStatus.Finished)
            return;

        Status = status;
    }
}
