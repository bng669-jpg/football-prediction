using Football.Infrastructure.ApiFootball;
using Football.Infrastructure.ApiFootball.Importers;
using Football.Infrastructure.ApiFootball.Options;
using Microsoft.Extensions.Options;

namespace Football.Worker;

public sealed class IngestionWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ApiFootballOptions _options;
    private readonly ILogger<IngestionWorker> _logger;

    public IngestionWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<ApiFootballOptions> options,
        ILogger<IngestionWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var enabled = _options.Leagues.Where(l => l.Enabled).ToList();

        if (enabled.Count == 0)
        {
            _logger.LogWarning("No hay competiciones habilitadas en la configuración. Saliendo.");
            return;
        }

        _logger.LogInformation(
            "Iniciando ingesta de {Count} competición(es).", enabled.Count);

        foreach (var league in enabled)
        {
            if (stoppingToken.IsCancellationRequested) break;

            _logger.LogInformation(
                "Procesando: {Name} (leagueId={Id}, season={Season})",
                league.Name, league.LeagueId, league.Season);

            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var importer = scope.ServiceProvider.GetRequiredService<FixtureImporter>();
                var result = await importer.ImportAsync(league.LeagueId, league.Season, stoppingToken);
                _logger.LogInformation("Resultado: {Result}", result);
            }
            catch (ApiFootballAuthException ex)
            {
                _logger.LogCritical(ex, "Error de autenticación. Verifica ApiFootball__ApiKey. Deteniendo ingesta.");
                break;
            }
            catch (ApiFootballQuotaException ex)
            {
                _logger.LogError(ex, "Límite de solicitudes alcanzado. Deteniendo ingesta.");
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error importando {Name}. Continuando con la siguiente.", league.Name);
            }
        }

        _logger.LogInformation("Ingesta finalizada.");
    }
}
