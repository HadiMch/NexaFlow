namespace NexaFlow.API.Services.SecurityActivity;

public sealed class AccountSecurityEventRetentionWorker(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<AccountSecurityEventRetentionWorker> logger)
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

        try
        {
            do
            {
                await CleanupAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            // Normal application shutdown.
        }
    }

    private async Task CleanupAsync(CancellationToken ct)
    {
        try
        {
            await using var scope =
                scopeFactory.CreateAsyncScope();

            var retention = scope.ServiceProvider
                .GetRequiredService<AccountSecurityEventRetentionService>();

            var total = 0;

            for (var batch = 0; batch < 10; batch++)
            {
                ct.ThrowIfCancellationRequested();

                var deleted = await retention.DeleteObsoleteAsync(ct);

                total += deleted;

                if (deleted < AccountSecurityEventRetentionService.BatchSize)
                {
                    break;
                }
            }

            if (total > 0)
            {
                logger.LogInformation(
                    "Removed {Count} obsolete account security events.",
                    total);
            }
        }
        catch (OperationCanceledException)
            when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            logger.LogWarning(
                "Security activity retention failed. Cleanup will be retried.");
        }
    }
}
