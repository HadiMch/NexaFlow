using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferResponseTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferResponseAuditTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Response_PersistsSingleTerminalAudit(
        bool accept)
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

        var sessionId =
            await WorkspaceOwnershipTransferSessionTestHelper
                .CreateSessionAsync(fixture.Db, recipient.Id);

        var id = issuance.TransferId!.Value;

        var service = CreateResponseService(fixture.Db);

        var result = await service.RespondAsync(
            id, recipient.Id, accept, sessionId: sessionId);

        Assert.Equal(
            accept
                ? WorkspaceOwnershipTransferResponseResult.Accepted
                : WorkspaceOwnershipTransferResponseResult.Declined,
            result);

        Assert.Equal(
            WorkspaceOwnershipTransferResponseResult.Unavailable,
            await service.RespondAsync(
                id, recipient.Id, accept, sessionId: sessionId));

        var events = await fixture.Db
            .WorkspaceOwnershipTransferAuditEvents
            .AsNoTracking()
            .Where(item => item.TransferId == id)
            .ToListAsync();

        Assert.Equal(2, events.Count);

        var terminal = Assert.Single(events, item =>
            item.Type != WorkspaceOwnershipTransferAuditType.Requested);

        Assert.Equal(workspace.Id, terminal.WorkspaceId);
        Assert.Equal(recipient.Id, terminal.ActorUserId);
        Assert.Equal(sessionId, terminal.SessionId);

        Assert.Equal(
            accept
                ? WorkspaceOwnershipTransferAuditType.Accepted
                : WorkspaceOwnershipTransferAuditType.Declined,
            terminal.Type);

        var transfer = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == id);

        Assert.Equal(
            accept ? transfer.AcceptedAt : transfer.DeclinedAt,
            terminal.OccurredAt);
    }
}
