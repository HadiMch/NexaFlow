using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferResponseTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferDeclineTests
{
    [Theory]
    [InlineData(WorkspaceRole.Member)]
    [InlineData(WorkspaceRole.Admin)]
    public async Task Decline_PreservesExistingOwnership(
        WorkspaceRole recipientRole)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture, recipientRole);

        var issuance = await CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            issuance.Status);

        var result = await CreateResponseService(fixture.Db)
            .RespondAsync(
                issuance.TransferId!.Value,
                recipient.Id,
                false);

        Assert.Equal(
            WorkspaceOwnershipTransferResponseResult.Declined,
            result);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == issuance.TransferId);

        Assert.NotNull(stored.DeclinedAt);
        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.CancelledAt);

        var memberships = await fixture.Db.WorkspaceMemberships
            .AsNoTracking()
            .Where(member => member.WorkspaceId == workspace.Id)
            .ToListAsync();

        Assert.Equal(owner.Id,
            Assert.Single(memberships,
                member => member.Role == WorkspaceRole.Owner)
                .UserId);

        Assert.Equal(recipientRole,
            memberships.Single(member =>
                member.UserId == recipient.Id).Role);

        var replacement = await CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            replacement.Status);

        Assert.NotEqual(
            issuance.TransferId,
            replacement.TransferId);
    }
}
