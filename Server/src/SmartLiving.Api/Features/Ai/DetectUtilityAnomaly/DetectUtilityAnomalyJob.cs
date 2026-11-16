namespace SmartLiving.Api.Features.Ai;

public sealed partial class DetectUtilityAnomalyJob(IServiceScopeFactory scopes, IHostEnvironment environment, TimeProvider clock,
    ILogger<DetectUtilityAnomalyJob> logger) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan FirstLookBack = TimeSpan.FromDays(45);
    private static readonly TimeSpan FirstRun = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Overlap = TimeSpan.FromMinutes(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (environment.IsEnvironment("Testing"))
        {
            return;
        }
        var since = clock.GetUtcNow().UtcDateTime - FirstLookBack;
        try
        {
            await Task.Delay(FirstRun, stoppingToken);
            using var timer = new PeriodicTimer(Interval);
            do
            {
                var started = clock.GetUtcNow().UtcDateTime;
                if (await RunOnceAsync(since, stoppingToken))
                {
                    since = started - Overlap;
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            return;
        }
    }

    public async Task<bool> RunOnceAsync(DateTime since, CancellationToken cancellationToken)
    {
        try
        {
            using var scope = scopes.CreateScope();
            var run = await scope.ServiceProvider.GetRequiredService<DetectUtilityAnomalyHandler>().HandleAsync(since, cancellationToken);
            LogRun(logger, run.Checked, run.Created);
            return !run.AiUnavailable;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogRunFailed(logger, exception);
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Utility anomaly detection checked {Checked} readings and stored {Created} alerts.")]
    private static partial void LogRun(ILogger logger, int @checked, int created);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Utility anomaly detection failed; it will retry on the next run.")]
    private static partial void LogRunFailed(ILogger logger, Exception exception);
}
