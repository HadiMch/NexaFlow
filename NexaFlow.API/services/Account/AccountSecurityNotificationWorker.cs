using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountSecurityNotificationWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<AccountSecurityNotificationOptions> options,
    TimeProvider timeProvider,
    ILogger<AccountSecurityNotificationWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var settings = options.Value;

        if (!settings.Enabled)
        {
            return;
        }

        var batchProcessor =
            new AccountSecurityNotificationBatchProcessor(
                scopeFactory, options);

        var pollingInterval = TimeSpan.FromSeconds(
            settings.PollingIntervalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await batchProcessor.ProcessBatchAsync(
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    "Account security notification batch failed. " +
                    "Exception type: {ExceptionType}.",
                    exception.GetType().Name);
            }

            try
            {
                await Task.Delay(
                    pollingInterval,
                    timeProvider,
                    stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
