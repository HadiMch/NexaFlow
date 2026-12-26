using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferResponseTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferResponseReplayTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task CompletedResponse_CannotBeReplayed(
        bool firstAccept,
        bool secondAccept)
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

        var transferId = issuance.TransferId!.Value;
        var service = CreateResponseService(fixture.Db);

        var first = await service.RespondAsync(
            transferId, recipient.Id, firstAccept);

        Assert.Equal(
            firstAccept
                ? WorkspaceOwnershipTransferResponseResult.Accepted
                : WorkspaceOwnershipTransferResponseResult.Declined,
            first);

        var original = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == transferId);

        var replay = await service.RespondAsync(
            transferId, recipient.Id, secondAccept);

        Assert.Equal(
            WorkspaceOwnershipTransferResponseResult.Unavailable,
            replay);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == transferId);

        Assert.Equal(original.AcceptedAt, stored.AcceptedAt);
        Assert.Equal(original.DeclinedAt, stored.DeclinedAt);
        Assert.Equal(original.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Equal(
            firstAccept ? recipient.Id : owner.Id,
            await fixture.Db.WorkspaceMemberships
                .Where(member =>
                    member.WorkspaceId == workspace.Id &&
                    member.Role == WorkspaceRole.Owner)
                .Select(member => member.UserId)
                .SingleAsync());
    }
}
