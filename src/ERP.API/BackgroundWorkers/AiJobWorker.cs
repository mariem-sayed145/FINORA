using ERP.Application.Services.Interfaces.AI;

namespace ERP.API.BackgroundWorkers;

/// <summary>
/// Picks queued AI jobs and runs them one at a time. A failing job is marked Failed by the processor; the worker
/// itself never stops because of one job (SRS-AI-006, SRS-ERR-503).
/// </summary>
public sealed class AiJobWorker : BackgroundService
{
    private static readonly TimeSpan IdleDelay = TimeSpan.FromSeconds(5);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AiJobWorker> _logger;

    public AiJobWorker(IServiceScopeFactory scopeFactory, IConfiguration configuration, ILogger<AiJobWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.Equals(_configuration["Ai:WorkerEnabled"], "false", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogInformation("AI worker is switched off (Ai:WorkerEnabled=false)");
            return;
        }

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var requeued = await scope.ServiceProvider.GetRequiredService<IAiJobProcessor>()
                .RequeueInterruptedAsync(stoppingToken);
            if (requeued > 0)
                _logger.LogWarning("{Count} interrupted AI jobs were queued again", requeued);
        }
        catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogError(exception, "Could not requeue interrupted AI jobs");
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            var didWork = false;

            try
            {
                using var scope = _scopeFactory.CreateScope();
                didWork = await scope.ServiceProvider.GetRequiredService<IAiJobProcessor>()
                    .ProcessNextAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "AI worker loop failed, will try again");
            }

            if (!didWork)
            {
                try
                {
                    await Task.Delay(IdleDelay, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
