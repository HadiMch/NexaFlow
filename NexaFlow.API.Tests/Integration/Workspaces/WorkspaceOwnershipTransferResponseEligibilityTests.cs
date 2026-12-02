using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferResponseTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferResponseEligibilityTests
{
    [Theory]
    [InlineData("inactive-owner")]
    [InlineData("inactive-recipient")]
    [InlineData("removed-recipient")]
    [InlineData("demoted-owner")]
    public async Task ChangedEligibility_PreventsAcceptance(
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

        switch (scenario)
        {
            case "inactive-owner":
            case "inactive-recipient":
                var userId = scenario == "inactive-owner"
                    ? owner.Id : recipient.Id;

                await fixture.Db.Users
                    .Where(user => user.Id == userId)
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

        var result = await CreateResponseService(fixture.Db)
            .RespondAsync(
                issuance.TransferId!.Value,
                recipient.Id,
                true);

        Assert.Equal(
            WorkspaceOwnershipTransferResponseResult.Unavailable,
            result);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == issuance.TransferId);

        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);
        Assert.Null(stored.CancelledAt);

        Assert.False(await fixture.Db.WorkspaceMemberships
            .AnyAsync(member =>
                member.WorkspaceId == workspace.Id &&
                member.UserId == recipient.Id &&
                member.Role == WorkspaceRole.Owner));
    }
}
