namespace Football.Worker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;

    public Worker(ILogger<Worker> logger) => _logger = logger;

    // Phase 3: implement ingestion logic here.
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.CompletedTask;
}
