using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferReadEligibilityTests
{
    [Theory]
    [InlineData("inactive-owner")]
    [InlineData("inactive-recipient")]
    [InlineData("removed-recipient")]
    [InlineData("demoted-owner")]
    public async Task ChangedEligibility_HidesIncomingTransfer(
        string scenario)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var issuance = await CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            issuance.Status);

        var service = new WorkspaceOwnershipTransferReadService(
            fixture.Db, TimeProvider.System);

        Assert.NotNull(await service.GetAsync(
            workspace.Id, recipient.Id));

        switch (scenario)
        {
            case "inactive-owner":
            case "inactive-recipient":
                var id = scenario == "inactive-owner"
                    ? owner.Id : recipient.Id;

                await fixture.Db.Users
                    .Where(user => user.Id == id)
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(
                            user => user.IsActive, false));
                break;

            case "removed-recipient":
                await fixture.Db.WorkspaceMemberships
                    .Where(member =>
                        member.WorkspaceId == workspace.Id &&
                        member.UserId == recipient.Id)
                    .ExecuteDeleteAsync();
                break;

            case "demoted-owner":
                await fixture.Db.WorkspaceMemberships
                    .Where(member =>
                        member.WorkspaceId == workspace.Id &&
                        member.UserId == owner.Id)
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(
                            member => member.Role,
                            WorkspaceRole.Admin));
                break;
        }

        fixture.Db.ChangeTracker.Clear();

        Assert.Null(await service.GetAsync(
            workspace.Id, recipient.Id));
    }
}
