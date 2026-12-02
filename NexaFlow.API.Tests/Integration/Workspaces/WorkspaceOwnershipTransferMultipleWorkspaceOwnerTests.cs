using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceMemberRoleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferMultipleWorkspaceOwnerTests
{
    [Fact]
    public async Task Account_CanOwnMultipleIndependentWorkspaces()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "multiple-workspace-owner");

        var first = await fixture.CreateWorkspaceAsync(owner);
        var second = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, first.Id, owner.Id);
        await SetOwnerAsync(fixture, second.Id, owner.Id);

        Assert.NotEqual(first.Id, second.Id);

        var count = await fixture.Db.WorkspaceMemberships
            .CountAsync(member =>
                member.UserId == owner.Id &&
                member.Role == WorkspaceRole.Owner &&
                (member.WorkspaceId == first.Id ||
                 member.WorkspaceId == second.Id));

        Assert.Equal(2, count);
    }
}
