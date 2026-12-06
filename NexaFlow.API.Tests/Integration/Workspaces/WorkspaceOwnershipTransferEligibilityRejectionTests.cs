using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferEligibilityRejectionTests
{
    [Theory]
    [InlineData("nonmember")]
    [InlineData("inactive-owner")]
    [InlineData("inactive-recipient")]
    [InlineData("wrong-owner")]
    [InlineData("same-user")]
    [InlineData("wrong-workspace")]
    [InlineData("empty-workspace")]
    [InlineData("recipient-already-owner")]
    [InlineData("invalid-role")]
    [InlineData("pending-workspace")]
    public async Task IneligibleTransfer_IsRejected(
        string scenario)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("transfer-owner");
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

        if (scenario == "recipient-already-owner")
        {
            await fixture.Db.WorkspaceMemberships
                .Where(member =>
                    member.WorkspaceId == workspace.Id &&
                    member.UserId == owner.Id)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        member => member.Role,
                        WorkspaceRole.Admin));
        }

        if (scenario != "nonmember")
        {
            fixture.Db.WorkspaceMemberships.Add(
                new WorkspaceMembership
                {
                    WorkspaceId = workspace.Id,
                    UserId = recipient.Id,
                    Role = scenario switch
                    {
                        "recipient-already-owner" => WorkspaceRole.Owner,
                        "invalid-role" => (WorkspaceRole)99,
                        _ => WorkspaceRole.Member
                    }
                });

            await fixture.Db.SaveChangesAsync();
        }

        if (scenario == "inactive-owner" ||
            scenario == "inactive-recipient")
        {
            var inactiveId = scenario == "inactive-owner"
                ? owner.Id
                : recipient.Id;

            await fixture.Db.Users
                .Where(user => user.Id == inactiveId)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        user => user.IsActive, false));
        }

        if (scenario == "pending-workspace")
        {
            await WorkspaceLifecycleTestHelper.MarkPendingAsync(
                fixture, workspace.Id, owner.Id);
        }


        var workspaceId = scenario switch
        {
            "wrong-workspace" => Guid.NewGuid(),
            "empty-workspace" => Guid.Empty,
            _ => workspace.Id
        };

        var ownerId = scenario == "wrong-owner"
            ? Guid.NewGuid().ToString()
            : owner.Id;

        var recipientId = scenario == "same-user"
            ? owner.Id
            : recipient.Id;

        var service =
            new WorkspaceOwnershipTransferEligibilityService(
                fixture.Db);

        Assert.False(await service.IsEligibleAsync(
            workspaceId, ownerId, recipientId));
    }
}
