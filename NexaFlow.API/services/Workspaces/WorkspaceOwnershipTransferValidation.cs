namespace NexaFlow.API.Services.Workspaces;

public static class WorkspaceOwnershipTransferValidation
{
    public static bool IsValidUserId(string? userId)
    {
        return !string.IsNullOrWhiteSpace(userId) &&
            userId.Length <= 450 &&
            !userId.Any(char.IsControl);
    }

    public static bool IsValidRequest(
        Guid workspaceId,
        string? ownerId,
        string? recipientId)
    {
        return workspaceId != Guid.Empty &&
            IsValidUserId(ownerId) &&
            IsValidUserId(recipientId) &&
            !string.Equals(
                ownerId,
                recipientId,
                StringComparison.Ordinal);
    }
}
