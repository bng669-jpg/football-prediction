namespace Football.Infrastructure.ApiFootball.Importers;

public sealed record ImportResult(
    int LeagueId,
    int Season,
    int Queried,
    int Created,
    int Updated,
    int Skipped,
    int Failed)
{
    public override string ToString() =>
        $"League={LeagueId} Season={Season} | " +
        $"queried={Queried} created={Created} updated={Updated} skipped={Skipped} failed={Failed}";
}
