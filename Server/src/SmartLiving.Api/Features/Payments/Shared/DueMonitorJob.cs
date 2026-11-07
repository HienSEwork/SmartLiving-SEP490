using SmartLiving.Infrastructure.Repositories;

namespace SmartLiving.Api.Features.Payments;

/// <summary>
/// UC-109 "the overdue job updates statuses": every <see cref="Interval"/>, for every owner with open dues, moves dues
/// past their due date to Overdue (resident and owner told once) and sends the "due soon" reminder, so this happens
/// even when nobody opens the payment screens. Not run in the Testing environment.
/// </summary>
public sealed partial class DueMonitorJob(IServiceScopeFactory scopes, IHostEnvironment environment, ILogger<DueMonitorJob> logger)
    : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromHours(1);
    private static readonly TimeSpan FirstRun = TimeSpan.FromMinutes(1);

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
                await RunOnceAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Host shutting down.
        }
    }

    /// <summary>One pass over every owner with open dues; a failure for one owner is logged and the others still run.</summary>
    public async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<Guid> owners;
        using (var scope = scopes.CreateScope())
        {
            owners = await scope.ServiceProvider.GetRequiredService<IMonthlyDueRepository>().ListOwnersWithOpenDuesAsync(cancellationToken);
        }
        foreach (var ownerId in owners)
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<PaymentAccessService>()
                    .RefreshAsync(new PaymentScope(ownerId, null), cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogRefreshFailed(logger, exception, ownerId);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Due monitor could not refresh the dues of owner {OwnerId}.")]
    private static partial void LogRefreshFailed(ILogger logger, Exception exception, Guid ownerId);
}
