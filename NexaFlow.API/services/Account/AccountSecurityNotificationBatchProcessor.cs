using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountSecurityNotificationBatchProcessor(
    IServiceScopeFactory scopeFactory,
    IOptions<AccountSecurityNotificationOptions> options)
{
    public async Task<int> ProcessBatchAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        await using (var scope =
            scopeFactory.CreateAsyncScope())
        {
            var recovery = scope.ServiceProvider
                .GetRequiredService<
                    AccountSecurityNotificationRecoveryService>();

            await recovery.RecoverExpiredAsync(
                cancellationToken);
        }

        await using (var scope =
            scopeFactory.CreateAsyncScope())
        {
            var reconciliation = scope.ServiceProvider
                .GetRequiredService<
                    AccountSecurityNotificationReconciliationService>();

            await reconciliation.ReconcileAsync(
                cancellationToken);
        }

        var processed = 0;

        for (var index = 0;
             index < options.Value.BatchSize;
             index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await using var scope =
                scopeFactory.CreateAsyncScope();

            var processor = scope.ServiceProvider
                .GetRequiredService<
                    AccountSecurityNotificationProcessor>();

            var result = await processor.ProcessNextAsync(
                cancellationToken);

            if (result ==
                AccountSecurityNotificationProcessingResult.NoNotification)
            {
                break;
            }

            processed++;
        }

        await using (var scope =
            scopeFactory.CreateAsyncScope())
        {
            var retention = scope.ServiceProvider
                .GetRequiredService<
                    AccountSecurityNotificationRetentionService>();

            await retention.DeleteExpiredAsync(
                cancellationToken);
        }

        return processed;
    }
}
