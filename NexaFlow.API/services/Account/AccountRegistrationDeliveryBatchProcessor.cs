using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationDeliveryBatchProcessor(
    IServiceScopeFactory scopeFactory,
    IOptions<AccountRegistrationDeliveryOptions> options,
    IOptions<AccountRegistrationOptions> registrationOptions)
{
    public async Task<int> ProcessBatchAsync(
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (!options.Value.Enabled ||
            !registrationOptions.Value.Enabled)
        {
            return 0;
        }

        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            var reconciliation = scope.ServiceProvider
                .GetRequiredService<
                    AccountRegistrationDeliveryReconciliationService>();

            await reconciliation.ReconcileAsync(ct);
        }

        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            var recovery = scope.ServiceProvider
                .GetRequiredService<
                    AccountRegistrationDeliveryRecoveryService>();

            await recovery.RecoverExpiredAsync(ct);
        }

        var processed = 0;

        for (var index = 0;
            index < options.Value.BatchSize;
            index++)
        {
            ct.ThrowIfCancellationRequested();

            await using var scope =
                scopeFactory.CreateAsyncScope();

            var processor = scope.ServiceProvider
                .GetRequiredService<
                    AccountRegistrationDeliveryProcessor>();

            var result = await processor.ProcessNextAsync(ct);

            if (result ==
                AccountRegistrationDeliveryProcessingResult.NoDelivery)
            {
                break;
            }

            processed++;
        }

        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            var retention = scope.ServiceProvider
                .GetRequiredService<
                    AccountRegistrationDeliveryRetentionService>();

            await retention.DeleteExpiredAsync(ct);
        }

        return processed;
    }
}
