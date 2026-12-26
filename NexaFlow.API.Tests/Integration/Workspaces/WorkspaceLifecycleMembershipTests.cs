using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceLifecycleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceLifecycleMembershipTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PendingWorkspace_BlocksMembershipMutation(
        bool remove)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("lifecycle-owner");
        var member = await fixture.CreateUserAsync("lifecycle-member");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetRoleAsync(
            fixture, workspace.Id, owner.Id, WorkspaceRole.Owner);

        fixture.Db.WorkspaceMemberships.Add(
            new WorkspaceMembership
            {
                WorkspaceId = workspace.Id,
                UserId = member.Id,
                Role = WorkspaceRole.Member
            });

        await fixture.Db.SaveChangesAsync();

        await MarkPendingAsync(
            fixture, workspace.Id, owner.Id);

        var service = new WorkspaceMembershipService(
            fixture.Db, TimeProvider.System);

        if (remove)
        {
            Assert.False(await service.RemoveMemberAsync(
                workspace.Id, owner.Id, member.Id,
                CancellationToken.None));
        }
        else
        {
            Assert.Null(await service.UpdateRoleAsync(
                workspace.Id, owner.Id, member.Id,
                WorkspaceRole.Admin, CancellationToken.None));
        }

        fixture.Db.ChangeTracker.Clear();

        var memberships = await fixture.Db.WorkspaceMemberships
            .AsNoTracking()
            .Where(item => item.WorkspaceId == workspace.Id)
            .ToListAsync();

        Assert.Equal(2, memberships.Count);

        Assert.Contains(memberships, item =>
            item.UserId == owner.Id &&
            item.Role == WorkspaceRole.Owner);

        Assert.Contains(memberships, item =>
            item.UserId == member.Id &&
            item.Role == WorkspaceRole.Member);
    }
}
