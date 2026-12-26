using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationDeliveryBatchProcessor(
    IServiceScopeFactory scopeFactory,
    IOptions<WorkspaceInvitationDeliveryOptions> options)
{
    public async Task<int> ProcessBatchAsync(
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (!options.Value.Enabled)
        {
            return 0;
        }

        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            var reconciliation = scope.ServiceProvider
                .GetRequiredService<
                    WorkspaceInvitationDeliveryReconciliationService>();

            await reconciliation.ReconcileAsync(ct);
        }

        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            var recovery = scope.ServiceProvider
                .GetRequiredService<
                    WorkspaceInvitationDeliveryRecoveryService>();

            await recovery.RecoverAsync(ct);
        }

        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            var retention = scope.ServiceProvider
                .GetRequiredService<
                    WorkspaceInvitationDeliveryRetentionService>();

            await retention.DeleteExpiredAsync(ct);
        }

        var processed = 0;

        for (var index = 0;
             index < options.Value.BatchSize;
             index++)
        {
            ct.ThrowIfCancellationRequested();

            await using var scope = scopeFactory.CreateAsyncScope();

            var processor = scope.ServiceProvider
                .GetRequiredService<
                    WorkspaceInvitationDeliveryProcessor>();

            var result = await processor.ProcessNextAsync(ct);

            if (result ==
                WorkspaceInvitationDeliveryProcessingResult.NoDelivery)
            {
                break;
            }

            processed++;
        }

        return processed;
    }
}
