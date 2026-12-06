using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceRestorationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceRestorationHttpExpiryTests
{
    [Fact]
    public async Task ExpiredRecoveryPeriod_CannotRestoreWorkspaceThroughHttp()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("restore-expiry-owner");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);
        await MarkPendingAsync(fixture, workspace.Id, owner.Id);

        var rawExpiredAt = DateTime.UtcNow.AddSeconds(-5);

        var expiredAt = new DateTime(
            rawExpiredAt.Ticks - rawExpiredAt.Ticks % 10,
            DateTimeKind.Utc);

        var expiredRequestedAt = expiredAt.AddDays(-30);

        var updated = await fixture.Db.Workspaces
            .Where(item => item.Id == workspace.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(
                    item => item.DeletionRequestedAt,
                    (DateTime?)expiredRequestedAt)
                .SetProperty(
                    item => item.PurgeEligibleAt,
                    (DateTime?)expiredAt));

        Assert.Equal(1, updated);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await RequestAsync(
            fixture, workspace.Id, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Workspaces
            .AsNoTracking()
            .SingleAsync(item => item.Id == workspace.Id);

        Assert.Equal(
            WorkspaceLifecycleStatus.PendingDeletion,
            stored.LifecycleStatus);

        Assert.Equal(expiredRequestedAt, stored.DeletionRequestedAt);
        Assert.Equal(expiredAt, stored.PurgeEligibleAt);
        Assert.Equal(owner.Id, stored.DeletionRequestedByUserId);

        Assert.True(await fixture.Db.WorkspaceMemberships.AnyAsync(
            item => item.WorkspaceId == workspace.Id &&
                    item.UserId == owner.Id));
    }
}
