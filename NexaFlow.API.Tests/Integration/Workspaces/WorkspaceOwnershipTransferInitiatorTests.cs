using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferInitiatorTests
{
    [Theory]
    [InlineData(WorkspaceRole.Member)]
    [InlineData(WorkspaceRole.Admin)]
    public async Task NonOwner_CannotInitiateTransfer(
        WorkspaceRole role)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("actual-owner");
        var actor = await fixture.CreateUserAsync("transfer-actor");
        var recipient = await fixture.CreateUserAsync("transfer-target");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await fixture.Db.WorkspaceMemberships
            .Where(member =>
                member.WorkspaceId == workspace.Id &&
                member.UserId == owner.Id)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    member => member.Role,
                    WorkspaceRole.Owner));

        fixture.Db.ChangeTracker.Clear();

        fixture.Db.WorkspaceMemberships.AddRange(
            new WorkspaceMembership
            {
                WorkspaceId = workspace.Id,
                UserId = actor.Id,
                Role = role
            },
            new WorkspaceMembership
            {
                WorkspaceId = workspace.Id,
                UserId = recipient.Id,
                Role = WorkspaceRole.Member
            });

        await fixture.Db.SaveChangesAsync();

        var service =
            new WorkspaceOwnershipTransferEligibilityService(
                fixture.Db);

        Assert.True(await service.IsEligibleAsync(
            workspace.Id, owner.Id, recipient.Id));

        Assert.False(await service.IsEligibleAsync(
            workspace.Id, actor.Id, recipient.Id));
    }
}
