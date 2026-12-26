using System.Net;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRemovalTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceMemberRemovalSuccessTests
{
    [Theory]
    [InlineData(WorkspaceRole.Owner, WorkspaceRole.Member)]
    [InlineData(WorkspaceRole.Admin, WorkspaceRole.Member)]
    [InlineData(WorkspaceRole.Owner, WorkspaceRole.Admin)]
    public async Task AuthorizedActor_CanRemoveTarget(
        WorkspaceRole actorRole, WorkspaceRole targetRole)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync(
            "remove-owner");

        var target = await fixture.CreateUserAsync(
            "remove-target");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        await AddMemberAsync(
            fixture, workspace.Id, target.Id, targetRole);

        var actor = owner;

        if (actorRole == WorkspaceRole.Admin)
        {
            actor = await fixture.CreateUserAsync("remove-admin-actor");

            await AddMemberAsync(
                fixture, workspace.Id, actor.Id, WorkspaceRole.Admin);
        }

        var csrf = await LoginAsync(fixture, actor.Email!);

        using var response = await DeleteAsync(
            fixture, workspace.Id, target.Id, csrf);

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        Assert.False(await MemberExistsAsync(
            fixture, workspace.Id, target.Id));

        Assert.True(await MemberExistsAsync(
            fixture, workspace.Id, owner.Id));
    }
}
