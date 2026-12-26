using NexaFlow.API.Data;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceOwnershipTransferCancellationTestHelper
{
    public static WorkspaceOwnershipTransferCancellationTestAdapter
        CreateCancellationService(
            AppDbContext db,
            TimeProvider? clock = null)
    {
        var service = new WorkspaceOwnershipTransferCancellationService(
            db,
            new WorkspaceInvitationOwnerLockService(db),
            clock ?? TimeProvider.System);

        return new WorkspaceOwnershipTransferCancellationTestAdapter(
            db, service);
    }
}
