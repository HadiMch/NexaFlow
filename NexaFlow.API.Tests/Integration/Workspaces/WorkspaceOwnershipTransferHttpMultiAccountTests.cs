using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferHttpTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferMultiAccountTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferHttpMultiAccountTests
{
    [Fact]
    public async Task IndependentAccounts_CanCompleteTransfer()
    {
        await using var fixture = new AuthenticationTestFixture(
            enableMultiAccountAuthentication: true);

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var first = await LoginIndependentAsync(
            fixture, owner.Email!);

        var second = await LoginIndependentAsync(
            fixture, recipient.Email!);

        Assert.NotEqual(first.SessionId, second.SessionId);

        fixture.SelectSession(first.SessionId);

        using var issued = await IssueAsync(
            fixture, workspace.Id, recipient.Id, first.Csrf);

        Assert.Equal(HttpStatusCode.Created, issued.StatusCode);

        var transfer = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.WorkspaceId == workspace.Id);

        fixture.SelectSession(second.SessionId);

        using var accepted = await PostAsync(
            fixture,
            $"{TransferRoute(transfer.Id)}/accept",
            second.Csrf,
            new { password = AuthenticationTestFixture.Password });

        Assert.Equal(
            HttpStatusCode.NoContent, accepted.StatusCode);

        var events = await fixture.Db
            .WorkspaceOwnershipTransferAuditEvents
            .AsNoTracking()
            .Where(item => item.TransferId == transfer.Id)
            .ToListAsync();

        var request = Assert.Single(events, item =>
            item.Type == WorkspaceOwnershipTransferAuditType.Requested);

        var acceptance = Assert.Single(events, item =>
            item.Type == WorkspaceOwnershipTransferAuditType.Accepted);

        Assert.Equal(owner.Id, request.ActorUserId);
        Assert.Equal(recipient.Id, acceptance.ActorUserId);

        Assert.Equal(Guid.Parse(first.SessionId), request.SessionId);
        Assert.Equal(Guid.Parse(second.SessionId), acceptance.SessionId);

        Assert.Equal(recipient.Id,
            await fixture.Db.WorkspaceMemberships
                .Where(member =>
                    member.WorkspaceId == workspace.Id &&
                    member.Role == WorkspaceRole.Owner)
                .Select(member => member.UserId)
                .SingleAsync());
    }
}
