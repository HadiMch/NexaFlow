using NexaFlow.API.Data;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceOwnershipTransferResponseTestHelper
{
    public static WorkspaceOwnershipTransferResponseTestAdapter
        CreateResponseService(
            AppDbContext db,
            TimeProvider? clock = null)
    {
        clock ??= TimeProvider.System;

        var service = new WorkspaceOwnershipTransferResponseService(
            db,
            new WorkspaceOwnershipTransferVerificationService(
                db,
                new WorkspaceOwnershipTransferEligibilityService(db),
                clock),
            new WorkspaceOwnershipTransferLockService(db),
            new WorkspaceOwnershipTransferConsumptionService(db),
            new WorkspaceOwnershipTransferRoleService(db),
            new WorkspaceOwnershipTransferInvitationService(
                db,
                new WorkspaceInvitationDeliveryCancellationService(db)),
            clock);

        return new WorkspaceOwnershipTransferResponseTestAdapter(db, service);
    }
}
