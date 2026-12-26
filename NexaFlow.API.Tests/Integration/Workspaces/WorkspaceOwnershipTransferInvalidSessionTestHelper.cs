using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceOwnershipTransferInvalidSessionTestHelper
{
    public static async Task<Guid> CreateAsync(
        AppDbContext db,
        string userId,
        string otherUserId,
        string scenario)
    {
        if (scenario == "empty")
        {
            return Guid.Empty;
        }

        if (scenario == "missing")
        {
            return Guid.NewGuid();
        }

        var sessionId =
            await WorkspaceOwnershipTransferSessionTestHelper
                .CreateSessionAsync(
                    db,
                    scenario == "wrong-account"
                        ? otherUserId : userId);

        Assert.NotEqual(Guid.Empty, sessionId);

        if (scenario == "revoked")
        {
            await db.AccountSessions
                .Where(item => item.Id == sessionId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        item => item.RevokedAt,
                        (DateTime?)DateTime.UtcNow)
                    .SetProperty(
                        item => item.RevocationReason,
                        "Logout"));
        }

        if (scenario == "expired")
        {
            var now = DateTime.UtcNow;

            await db.AccountSessions
                .Where(item => item.Id == sessionId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(
                        item => item.CreatedAt,
                        now.AddHours(-9))
                    .SetProperty(
                        item => item.LastSeenAt,
                        now.AddHours(-9))
                    .SetProperty(
                        item => item.ExpiresAt,
                        now.AddHours(-1)));
        }

        return sessionId;
    }
}
