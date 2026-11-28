namespace NexaFlow.API.Services.Sessions;

public sealed class AccountSessionRetentionWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<AccountSessionRetentionWorker> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval =
        TimeSpan.FromHours(6);

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(
            Interval,
            timeProvider);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope =
                    scopeFactory.CreateAsyncScope();

                var retention = scope.ServiceProvider
                    .GetRequiredService<
                        AccountSessionRetentionService>();

                var deleted = await retention.DeleteObsoleteAsync(
                    stoppingToken);

                if (deleted > 0)
                {
                    logger.LogInformation(
                        "Removed {Count} obsolete account sessions.",
                        deleted);
                }
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception)
            {
                logger.LogWarning(
                    "Account session retention failed. " +
                    "Cleanup will be retried.");
            }
        }
    }
}
