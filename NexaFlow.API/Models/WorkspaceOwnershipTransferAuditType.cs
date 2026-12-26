namespace NexaFlow.API.Models;

public enum WorkspaceOwnershipTransferAuditType
{
    Requested = 1,
    Accepted = 2,
    Declined = 3,
    Cancelled = 4,
    RecipientRemoved = 5
}
