using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class PasswordResetRequestWorker(
    PasswordResetRequestQueue queue,
    IServiceScopeFactory scopeFactory,
    IOptions<AccountSecurityOptions> options,
    ILogger<PasswordResetRequestWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        if (!options.Value.PasswordResetEnabled)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            PasswordResetQueueItem item;

            try
            {
                item = await queue.DequeueAsync(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }

            try
            {
                await using var scope =
                    scopeFactory.CreateAsyncScope();

                var processor = scope.ServiceProvider
                    .GetRequiredService<
                        IPasswordResetRequestProcessor>();

                await processor.ProcessAsync(
                    item,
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
                    "Password recovery processing failed. " +
                    "Exception type: {ExceptionType}.",
                    exception.GetType().Name);
            }
        }
    }
}
