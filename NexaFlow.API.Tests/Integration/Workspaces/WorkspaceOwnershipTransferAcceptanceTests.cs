using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferResponseTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferAcceptanceTests
{
    [Theory]
    [InlineData(WorkspaceRole.Member)]
    [InlineData(WorkspaceRole.Admin)]
    public async Task Acceptance_AtomicallyTransfersOwnership(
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

        var transferId = issuance.TransferId!.Value;

        var original = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == transferId);

        var result = await CreateResponseService(fixture.Db)
            .RespondAsync(transferId, recipient.Id, true);

        Assert.Equal(
            WorkspaceOwnershipTransferResponseResult.Accepted,
            result);

        var memberships = await fixture.Db.WorkspaceMemberships
            .AsNoTracking()
            .Where(member => member.WorkspaceId == workspace.Id)
            .ToListAsync();

        var currentOwner = Assert.Single(
            memberships,
            member => member.Role == WorkspaceRole.Owner);

        Assert.Equal(recipient.Id, currentOwner.UserId);

        Assert.Equal(WorkspaceRole.Admin,
            memberships.Single(member =>
                member.UserId == owner.Id).Role);

        Assert.Equal(2, memberships.Count);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == transferId);

        Assert.NotNull(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);
        Assert.Null(stored.CancelledAt);

        Assert.NotEqual(
            original.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.True(stored.AcceptedAt >= stored.CreatedAt);
        Assert.True(stored.AcceptedAt < stored.ExpiresAt);
    }
}
