using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal sealed class WorkspaceOwnershipTransferIssuanceTestAdapter(
    AppDbContext db,
    WorkspaceOwnershipTransferIssuanceService service)
{
    public async Task<WorkspaceOwnershipTransferIssuanceResult>
        IssueAsync(
            Guid workspaceId,
            string? ownerId,
            string? recipientId,
            CancellationToken ct = default,
            string? expectedSecurityStamp = null,
            bool requirePasswordConfirmation = false,
            Guid? sessionId = null)
    {
        ct.ThrowIfCancellationRequested();

        var stamp = requirePasswordConfirmation
            ? expectedSecurityStamp
            : await db.Users.AsNoTracking()
                .Where(user => user.Id == ownerId)
                .Select(user => user.SecurityStamp)
                .SingleOrDefaultAsync(ct);

        var authenticatedSession = sessionId ??
            await WorkspaceOwnershipTransferSessionTestHelper
                .CreateSessionAsync(db, ownerId, ct);

        return await service.IssueAsync(
            workspaceId, ownerId, recipientId, ct, stamp, authenticatedSession);
    }
}
