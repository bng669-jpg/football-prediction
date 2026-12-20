namespace Football.Domain.Enums;

public enum MatchStatus
{
    Unknown = 0,
    Scheduled,
    Live,
    Finished,
    Postponed,
    Cancelled,
    Abandoned
}
