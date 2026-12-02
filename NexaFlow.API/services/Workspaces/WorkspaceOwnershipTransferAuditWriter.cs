using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

internal sealed class WorkspaceOwnershipTransferAuditWriter(
    AppDbContext db)
{
    public WorkspaceOwnershipTransferAuditEvent Add(
        Guid workspaceId,
        Guid transferId,
        string actorUserId,
        WorkspaceOwnershipTransferAuditType type,
        Guid? sessionId,
        DateTime occurredAt)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Ownership audit requires a transaction.");
        }

        if (workspaceId == Guid.Empty ||
            transferId == Guid.Empty ||
            !WorkspaceOwnershipTransferValidation
                .IsValidUserId(actorUserId) ||
            !Enum.IsDefined(type) ||
            occurredAt.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("Invalid ownership audit event.");
        }

        if (type == WorkspaceOwnershipTransferAuditType.RecipientRemoved
                ? sessionId.HasValue
                : !sessionId.HasValue || sessionId == Guid.Empty)
        {
            throw new ArgumentException("Invalid audit session.");
        }

        var item = new WorkspaceOwnershipTransferAuditEvent
        {
            Id = Guid.NewGuid(),
            WorkspaceId = workspaceId,
            TransferId = transferId,
            ActorUserId = actorUserId,
            Type = type,
            SessionId = sessionId,
            OccurredAt = occurredAt
        };

        db.WorkspaceOwnershipTransferAuditEvents.Add(item);

        return item;
    }
}
