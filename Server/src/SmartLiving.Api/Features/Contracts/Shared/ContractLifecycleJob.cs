namespace SmartLiving.Api.Features.Contracts;

/// <summary>
/// Runs <see cref="ContractLifecycleService"/> every <see cref="Interval"/> so contracts expire and reminders go out even
/// when nobody opens the contract screens. Not run in the Testing environment (tests call the service directly).
/// </summary>
public sealed partial class ContractLifecycleJob(IServiceScopeFactory scopes, IHostEnvironment environment, ILogger<ContractLifecycleJob> logger)
    : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromHours(6);
    private static readonly TimeSpan FirstRun = TimeSpan.FromMinutes(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (environment.IsEnvironment("Testing"))
        {
            return;
        }
        try
        {
            await Task.Delay(FirstRun, stoppingToken);
            using var timer = new PeriodicTimer(Interval);
            do
            {
                try
                {
                    using var scope = scopes.CreateScope();
                    var (expired, reminded) = await scope.ServiceProvider.GetRequiredService<ContractLifecycleService>().RunAsync(stoppingToken);
                    if (expired + reminded > 0)
                    {
                        LogRun(logger, expired, reminded);
                    }
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    LogFailed(logger, exception);
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host shutting down.
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Contract lifecycle: {Expired} expired, {Reminded} reminded.")]
    private static partial void LogRun(ILogger logger, int expired, int reminded);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Contract lifecycle run failed.")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
