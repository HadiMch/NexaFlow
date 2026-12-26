using NexaFlow.API.Data;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal sealed class WorkspaceOwnershipTransferCancellationTestAdapter(
    AppDbContext db,
    WorkspaceOwnershipTransferCancellationService service)
{
    public async Task<WorkspaceOwnershipTransferCancellationResult>
        CancelAsync(
            Guid workspaceId,
            Guid transferId,
            string? ownerId,
            CancellationToken ct = default,
            Guid? sessionId = null)
    {
        var authenticatedSession = sessionId ??
            await WorkspaceOwnershipTransferSessionTestHelper
                .CreateSessionAsync(db, ownerId, ct);

        return await service.CancelAsync(
            workspaceId,
            transferId,
            ownerId,
            authenticatedSession,
            ct);
    }
}
