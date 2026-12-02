using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferIssuanceAuditTests
{
    [Fact]
    public async Task Issuance_PersistsAuthenticatedAuditEvent()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var sessionId =
            await WorkspaceOwnershipTransferSessionTestHelper
                .CreateSessionAsync(fixture.Db, owner.Id);

        var result = await CreateService(fixture.Db)
            .IssueAsync(
                workspace.Id,
                owner.Id,
                recipient.Id,
                sessionId: sessionId);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            result.Status);

        var audit = await fixture.Db
            .WorkspaceOwnershipTransferAuditEvents
            .AsNoTracking()
            .SingleAsync(item =>
                item.TransferId == result.TransferId);

        Assert.Equal(workspace.Id, audit.WorkspaceId);
        Assert.Equal(owner.Id, audit.ActorUserId);
        Assert.Equal(sessionId, audit.SessionId);

        Assert.Equal(
            WorkspaceOwnershipTransferAuditType.Requested,
            audit.Type);

        var transfer = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == result.TransferId);

        Assert.Equal(transfer.CreatedAt, audit.OccurredAt);

        Assert.NotEqual(Guid.Empty, audit.Id);
    }
}
