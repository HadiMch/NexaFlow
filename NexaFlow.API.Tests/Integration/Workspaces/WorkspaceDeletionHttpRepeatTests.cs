using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceDeletionHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceDeletionHttpRepeatTests
{
    [Fact]
    public async Task RepeatedRequest_DoesNotExtendRecoveryPeriod()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("deletion-repeat-owner");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var first = await RequestAsync(
            fixture, workspace.Id, csrf);

        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);

        fixture.Db.ChangeTracker.Clear();

        var original = await fixture.Db.Workspaces
            .AsNoTracking()
            .SingleAsync(item => item.Id == workspace.Id);

        var originalRequestedAt = original.DeletionRequestedAt;
        var originalPurgeAt = original.PurgeEligibleAt;

        using var second = await RequestAsync(
            fixture, workspace.Id, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, second.StatusCode);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Workspaces
            .AsNoTracking()
            .SingleAsync(item => item.Id == workspace.Id);

        Assert.Equal(originalRequestedAt, stored.DeletionRequestedAt);
        Assert.Equal(originalPurgeAt, stored.PurgeEligibleAt);
        Assert.Equal(
            WorkspaceLifecycleStatus.PendingDeletion,
            stored.LifecycleStatus);
    }
}
