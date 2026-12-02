using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceOwnershipTransferTestHelper
{
    public static WorkspaceOwnershipTransfer CreateTransfer(
        Guid workspaceId,
        string ownerId,
        string recipientId)
    {
        var now = DateTime.UtcNow;

        return new WorkspaceOwnershipTransfer
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspaceId,
            RequestedByUserId = ownerId,
            RecipientUserId = recipientId,
            CreatedAt = now,
            ExpiresAt = now.AddHours(24),
            ConcurrencyStamp = Guid.NewGuid()
        };
    }
}
