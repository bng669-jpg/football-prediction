using Football.Domain.Entities;
using Football.Domain.Enums;
using Football.Infrastructure.ApiFootball.Dtos;
using Football.Infrastructure.ApiFootball.Mapping;
using Football.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Football.Infrastructure.ApiFootball.Importers;

public sealed class FixtureImporter
{
    private readonly IApiFootballClient _client;
    private readonly FootballDbContext _db;
    private readonly ILogger<FixtureImporter> _logger;

    public FixtureImporter(
        IApiFootballClient client,
        FootballDbContext db,
        ILogger<FixtureImporter> logger)
    {
        _client = client;
        _db = db;
        _logger = logger;
    }

    public async Task<ImportResult> ImportAsync(
        int leagueId, int season, CancellationToken ct = default)
    {
        _logger.LogInformation(
            "Iniciando importación: leagueId={LeagueId} season={Season}", leagueId, season);

        int queried = 0, created = 0, updated = 0, skipped = 0, failed = 0;

        // Load existing entities into memory to minimize DB round-trips per page.
        var leagues = await _db.Leagues.ToDictionaryAsync(l => l.ExternalId, ct);
        var seasons = await _db.Seasons.ToDictionaryAsync(
            s => (s.LeagueId, s.Year), ct);
        var teams = await _db.Teams.ToDictionaryAsync(t => t.ExternalId, ct);
        var matches = await _db.Matches
            .Where(m => m.Season.Year == season && m.Season.League.ExternalId == leagueId)
            .ToDictionaryAsync(m => m.ExternalId, ct);

        // Determine total pages before iterating.
        var firstPage = await _client.GetFixturesAsync(leagueId, season, page: 1, ct);
        int totalPages = firstPage.Paging.Total;
        queried += firstPage.Results;

        _logger.LogInformation(
            "LeagueId={LeagueId} Season={Season}: {Total} fixtures en {Pages} página(s)",
            leagueId, season, firstPage.Results, totalPages);

        for (int page = 1; page <= totalPages; page++)
        {
            var envelope = page == 1 ? firstPage
                : await _client.GetFixturesAsync(leagueId, season, page, ct);

            if (page > 1) queried += envelope.Results;

            foreach (var dto in envelope.Response)
            {
                try
                {
                    var (c, u, s) = ProcessFixture(dto, leagues, seasons, teams, matches);
                    created += c; updated += u; skipped += s;
                }
                catch (Exception ex)
                {
                    failed++;
                    _logger.LogWarning(
                        ex, "Error procesando fixture {FixtureId}", dto.Fixture.Id);
                }
            }

            await _db.SaveChangesAsync(ct);
            _logger.LogInformation(
                "Página {Page}/{Total} guardada. Acumulado: created={C} updated={U} skipped={S} failed={F}",
                page, totalPages, created, updated, skipped, failed);
        }

        var result = new ImportResult(leagueId, season, queried, created, updated, skipped, failed);
        _logger.LogInformation("Importación completada. {Result}", result);
        return result;
    }

    private (int created, int updated, int skipped) ProcessFixture(
        FixtureDto dto,
        Dictionary<int, League> leagues,
        Dictionary<(Guid, int), Season> seasons,
        Dictionary<int, Team> teams,
        Dictionary<int, Match> matches)
    {
        int created = 0, updated = 0, skipped = 0;

        if (dto.Fixture.Date is null)
        {
            skipped++;
            _logger.LogDebug("Fixture {Id} sin fecha, omitido.", dto.Fixture.Id);
            return (created, updated, skipped);
        }

        // ── League ──────────────────────────────────────────────────────────
        if (!leagues.TryGetValue(dto.League.Id, out var league))
        {
            league = League.Create(dto.League.Id, dto.League.Name, dto.League.Country);
            _db.Leagues.Add(league);
            leagues[dto.League.Id] = league;
        }

        // ── Season ───────────────────────────────────────────────────────────
        if (!seasons.TryGetValue((league.Id, dto.League.Season), out var season))
        {
            season = Season.Create(league.Id, dto.League.Season);
            _db.Seasons.Add(season);
            seasons[(league.Id, dto.League.Season)] = season;
        }

        // ── Teams ────────────────────────────────────────────────────────────
        if (!teams.TryGetValue(dto.Teams.Home.Id, out var homeTeam))
        {
            homeTeam = Team.Create(dto.Teams.Home.Id, dto.Teams.Home.Name);
            _db.Teams.Add(homeTeam);
            teams[dto.Teams.Home.Id] = homeTeam;
        }

        if (!teams.TryGetValue(dto.Teams.Away.Id, out var awayTeam))
        {
            awayTeam = Team.Create(dto.Teams.Away.Id, dto.Teams.Away.Name);
            _db.Teams.Add(awayTeam);
            teams[dto.Teams.Away.Id] = awayTeam;
        }

        // ── Match ────────────────────────────────────────────────────────────
        var status = StatusMapper.Map(dto.Fixture.Status.Short);

        if (matches.TryGetValue(dto.Fixture.Id, out var match))
        {
            // Already exists: only update if not already Finished.
            if (match.Status == MatchStatus.Finished)
            {
                skipped++;
                return (created, updated, skipped);
            }

            if (status == MatchStatus.Finished
                && dto.Goals.Home.HasValue && dto.Goals.Away.HasValue)
            {
                match.UpdateResult(dto.Goals.Home.Value, dto.Goals.Away.Value);
            }
            else
            {
                match.UpdateStatus(status);
            }

            updated++;
        }
        else
        {
            // Always create as Scheduled so UpdateResult / UpdateStatus guards work correctly.
            match = Match.Create(
                dto.Fixture.Id,
                season.Id,
                homeTeam.Id,
                awayTeam.Id,
                dto.Fixture.Date.Value);

            if (status == MatchStatus.Finished
                && dto.Goals.Home.HasValue && dto.Goals.Away.HasValue)
            {
                match.UpdateResult(dto.Goals.Home.Value, dto.Goals.Away.Value);
            }
            else
            {
                match.UpdateStatus(status);
            }

            _db.Matches.Add(match);
            matches[dto.Fixture.Id] = match;
            created++;
        }

        return (created, updated, skipped);
    }
}
