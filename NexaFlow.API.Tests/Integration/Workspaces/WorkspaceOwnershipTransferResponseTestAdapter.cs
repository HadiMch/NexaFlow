using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal sealed class WorkspaceOwnershipTransferResponseTestAdapter(
    AppDbContext db,
    WorkspaceOwnershipTransferResponseService service)
{
    public async Task<WorkspaceOwnershipTransferResponseResult>
        RespondAsync(
            Guid transferId,
            string? recipientId,
            bool accept,
            CancellationToken ct = default,
            string? expectedSecurityStamp = null,
            bool requirePasswordConfirmation = false,
            Guid? sessionId = null)
    {
        ct.ThrowIfCancellationRequested();

        var stamp = expectedSecurityStamp;

        if (accept && !requirePasswordConfirmation)
        {
            stamp = await db.Users.AsNoTracking()
                .Where(user => user.Id == recipientId)
                .Select(user => user.SecurityStamp)
                .SingleOrDefaultAsync(ct);
        }

        var authenticatedSession = sessionId ??
            await WorkspaceOwnershipTransferSessionTestHelper
                .CreateSessionAsync(db, recipientId, ct);

        return await service.RespondAsync(
            transferId, recipientId, accept, ct, stamp, authenticatedSession);
    }
}
