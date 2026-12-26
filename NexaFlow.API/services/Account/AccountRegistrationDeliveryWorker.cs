using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationDeliveryWorker(
    AccountRegistrationDeliveryBatchProcessor processor,
    IOptions<AccountRegistrationDeliveryOptions> options,
    IOptions<AccountRegistrationOptions> registrationOptions,
    TimeProvider timeProvider,
    ILogger<AccountRegistrationDeliveryWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled ||
            !registrationOptions.Value.Enabled)
        {
            return;
        }

        var interval = TimeSpan.FromSeconds(
            options.Value.PollingIntervalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await processor.ProcessBatchAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    "Account registration delivery batch failed. " +
                    "Exception type: {ExceptionType}.",
                    exception.GetType().Name);
            }

            try
            {
                await Task.Delay(
                    interval,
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
