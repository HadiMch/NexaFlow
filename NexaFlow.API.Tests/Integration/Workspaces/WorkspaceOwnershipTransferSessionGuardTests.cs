using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferSessionGuardTests
{
    [Theory]
    [InlineData("valid", true)]
    [InlineData("revoked", false)]
    [InlineData("expired", false)]
    [InlineData("future", false)]
    [InlineData("wrong-user", false)]
    [InlineData("missing-session", false)]
    [InlineData("empty-session", false)]
    [InlineData("missing-user", false)]
    public async Task SessionEligibility_IsEnforced(
        string scenario,
        bool expected)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("session-guard");

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        var now = DateTime.UtcNow;

        var session = new AccountSession
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            CreatedAt = now.AddHours(-1),
            ExpiresAt = now.AddHours(7),
            LastSeenAt = now
        };

        switch (scenario)
        {
            case "revoked":
                session.RevokedAt = now;
                session.RevocationReason = "Logout";
                break;
            case "expired":
                session.ExpiresAt = now.AddMinutes(-1);
                session.LastSeenAt = session.CreatedAt;
                break;
            case "future":
                session.CreatedAt = now.AddHours(1);
                session.LastSeenAt = session.CreatedAt;
                break;
        }

        fixture.Db.AccountSessions.Add(session);
        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var sessionId = scenario switch
        {
            "missing-session" => Guid.NewGuid(),
            "empty-session" => Guid.Empty,
            _ => session.Id
        };

        var userId = scenario switch
        {
            "wrong-user" => Guid.NewGuid().ToString(),
            "missing-user" => null,
            _ => user.Id
        };

        var guard = new WorkspaceOwnershipTransferSessionGuard(
            fixture.Db, TimeProvider.System);

        Assert.Equal(expected,
            await guard.AcquireAsync(sessionId, userId));

        await transaction.RollbackAsync();
    }
}
