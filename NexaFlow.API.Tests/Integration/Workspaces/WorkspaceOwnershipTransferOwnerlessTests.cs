using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferOwnerlessTests
{
    [Fact]
    public async Task WorkspaceWithoutOwner_RejectsTransfer()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var actor = await fixture.CreateUserAsync("ownerless-actor");
        var recipient = await fixture.CreateUserAsync("ownerless-target");

        var workspace = await fixture.CreateWorkspaceAsync(actor);

        fixture.Db.WorkspaceMemberships.Add(
            new WorkspaceMembership
            {
                WorkspaceId = workspace.Id,
                UserId = recipient.Id,
                Role = WorkspaceRole.Admin
            });

        await fixture.Db.SaveChangesAsync();

        var service =
            new WorkspaceOwnershipTransferEligibilityService(
                fixture.Db);

        Assert.False(await service.IsEligibleAsync(
            workspace.Id, actor.Id, recipient.Id));
    }
}
