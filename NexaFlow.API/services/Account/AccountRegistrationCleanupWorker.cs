using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationCleanupWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<AccountRegistrationOptions> options,
    IOptions<AccountRegistrationDeliveryOptions> deliveryOptions,
    TimeProvider timeProvider,
    ILogger<AccountRegistrationCleanupWorker> logger)
    : BackgroundService
{
    public static readonly TimeSpan PollingInterval =
        TimeSpan.FromMinutes(5);

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled ||
            !options.Value.CleanupEnabled ||
            !deliveryOptions.Value.Enabled)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope =
                    scopeFactory.CreateAsyncScope();

                var cleanup = scope.ServiceProvider
                    .GetRequiredService<
                        AccountRegistrationCleanupService>();

                await cleanup.DeleteExpiredAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning(
                    "Registration cleanup batch failed. " +
                    "Exception type: {ExceptionType}.",
                    exception.GetType().Name);
            }

            try
            {
                await Task.Delay(
                    PollingInterval,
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
