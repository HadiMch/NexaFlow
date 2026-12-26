using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceLifecycleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceLifecycleManagementTests
{
    [Fact]
    public async Task Listing_ExcludesPendingWorkspace()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("lifecycle-list");

        var pending = await fixture.CreateWorkspaceAsync(user);
        var active = await fixture.CreateWorkspaceAsync(user);

        await MarkPendingAsync(
            fixture, pending.Id, user.Id);

        var service = new WorkspaceService(fixture.Db);

        var result = await service.GetAllAsync(
            user.Id, CancellationToken.None);

        Assert.DoesNotContain(
            result, item => item.Id == pending.Id);

        Assert.Contains(
            result, item => item.Id == active.Id);
    }

    [Theory]
    [InlineData(WorkspaceRole.Owner)]
    [InlineData(WorkspaceRole.Admin)]
    public async Task PendingWorkspace_CannotBeRenamed(
        WorkspaceRole role)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("lifecycle-rename");
        var workspace = await fixture.CreateWorkspaceAsync(user);

        await SetRoleAsync(
            fixture, workspace.Id, user.Id, role);

        await MarkPendingAsync(
            fixture, workspace.Id, user.Id);

        var service = new WorkspaceService(fixture.Db);

        var result = await service.RenameAsync(
            workspace.Id,
            user.Id,
            "Unauthorized rename",
            CancellationToken.None);

        Assert.Null(result);

        var stored = await fixture.Db.Workspaces
            .AsNoTracking()
            .SingleAsync(item => item.Id == workspace.Id);

        Assert.Equal(workspace.Name, stored.Name);
    }
}
