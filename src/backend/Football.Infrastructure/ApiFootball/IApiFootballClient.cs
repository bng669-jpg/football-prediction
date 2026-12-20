using Football.Infrastructure.ApiFootball.Dtos;

namespace Football.Infrastructure.ApiFootball;

public interface IApiFootballClient
{
    Task<ApiFootballEnvelope<FixtureDto>> GetFixturesAsync(
        int leagueId, int season, int page = 1, CancellationToken ct = default);
}
