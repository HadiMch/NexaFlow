using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceRestorationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceRestorationHttpRepeatTests
{
    [Fact]
    public async Task RepeatedRestoration_DoesNotChangeActiveWorkspace()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("restore-repeat-owner");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);
        await MarkPendingAsync(fixture, workspace.Id, owner.Id);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var first = await RequestAsync(
            fixture, workspace.Id, csrf);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        fixture.Db.ChangeTracker.Clear();

        var afterFirst = await fixture.Db.Workspaces
            .AsNoTracking()
            .SingleAsync(item => item.Id == workspace.Id);

        Assert.Equal(
            WorkspaceLifecycleStatus.Active,
            afterFirst.LifecycleStatus);

        Assert.Null(afterFirst.DeletionRequestedAt);
        Assert.Null(afterFirst.PurgeEligibleAt);
        Assert.Null(afterFirst.DeletionRequestedByUserId);

        using var second = await RequestAsync(
            fixture, workspace.Id, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, second.StatusCode);

        fixture.Db.ChangeTracker.Clear();

        var afterSecond = await fixture.Db.Workspaces
            .AsNoTracking()
            .SingleAsync(item => item.Id == workspace.Id);

        Assert.Equal(
            WorkspaceLifecycleStatus.Active,
            afterSecond.LifecycleStatus);

        Assert.Null(afterSecond.DeletionRequestedAt);
        Assert.Null(afterSecond.PurgeEligibleAt);
        Assert.Null(afterSecond.DeletionRequestedByUserId);

        Assert.True(await fixture.Db.WorkspaceMemberships.AnyAsync(
            item => item.WorkspaceId == workspace.Id &&
                    item.UserId == owner.Id));
    }
}
