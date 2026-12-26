using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceOwnershipTransferFactory(
    TimeProvider timeProvider)
{
    public static readonly TimeSpan Lifetime =
        TimeSpan.FromHours(24);

    public WorkspaceOwnershipTransfer Create(
        Guid workspaceId,
        string ownerId,
        string recipientId)
    {
        if (!WorkspaceOwnershipTransferValidation.IsValidRequest(
                workspaceId, ownerId, recipientId))
        {
            throw new ArgumentException(
                "Invalid ownership transfer participants.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        return new WorkspaceOwnershipTransfer
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspaceId,
            RequestedByUserId = ownerId,
            RecipientUserId = recipientId,
            CreatedAt = now,
            ExpiresAt = now.Add(Lifetime),
            ConcurrencyStamp = Guid.NewGuid()
        };
    }
}
