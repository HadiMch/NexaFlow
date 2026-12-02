namespace NexaFlow.API.Models;

public sealed class WorkspaceOwnershipTransferAuditEvent
{
    public Guid Id { get; set; }

    public Guid WorkspaceId { get; set; }

    public Guid TransferId { get; set; }

    public string ActorUserId { get; set; } = string.Empty;

    public Guid? SessionId { get; set; }

    public WorkspaceOwnershipTransferAuditType Type { get; set; }

    public DateTime OccurredAt { get; set; }
}
