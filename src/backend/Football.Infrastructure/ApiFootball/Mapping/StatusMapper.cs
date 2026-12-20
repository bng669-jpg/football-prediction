using Football.Domain.Enums;

namespace Football.Infrastructure.ApiFootball.Mapping;

public static class StatusMapper
{
    public static MatchStatus Map(string shortCode) => shortCode switch
    {
        "NS" or "TBD"                                    => MatchStatus.Scheduled,
        "1H" or "HT" or "2H" or "ET" or "BT"
            or "P" or "SUSP" or "INT" or "LIVE"          => MatchStatus.Live,
        "FT" or "AET" or "PEN" or "AWD" or "WO"         => MatchStatus.Finished,
        "PST"                                             => MatchStatus.Postponed,
        "CANC"                                            => MatchStatus.Cancelled,
        "ABD"                                             => MatchStatus.Abandoned,
        _                                                 => MatchStatus.Unknown
    };
}
