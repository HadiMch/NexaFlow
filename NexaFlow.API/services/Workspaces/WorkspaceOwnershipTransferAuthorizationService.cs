using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Workspaces;

internal sealed class WorkspaceOwnershipTransferAuthorizationService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<bool> AuthorizeSensitiveOperationAsync(
        string userId,
        string? expectedSecurityStamp,
        Guid sessionId,
        CancellationToken ct)
    {
        var security =
            new WorkspaceOwnershipTransferSecurityGuard(db);

        if (!await security.IsCurrentAsync(
                userId, expectedSecurityStamp, ct))
        {
            return false;
        }

        return await AuthorizeSessionAsync(
            userId, sessionId, ct);
    }

    public Task<bool> AuthorizeSessionAsync(
        string? userId,
        Guid sessionId,
        CancellationToken ct)
    {
        return new WorkspaceOwnershipTransferSessionGuard(
                db, timeProvider)
            .AcquireAsync(sessionId, userId, ct);
    }
}
