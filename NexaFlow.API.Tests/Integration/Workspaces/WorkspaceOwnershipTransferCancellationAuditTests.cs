using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferCancellationTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferCancellationAuditTests
{
    [Fact]
    public async Task Cancellation_PersistsSingleTerminalAudit()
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
                .CreateSessionAsync(fixture.Db, owner.Id);

        var id = issuance.TransferId!.Value;

        var service = CreateCancellationService(fixture.Db);

        Assert.Equal(
            WorkspaceOwnershipTransferCancellationResult.Cancelled,
            await service.CancelAsync(
                workspace.Id, id, owner.Id,
                sessionId: sessionId));

        Assert.Equal(
            WorkspaceOwnershipTransferCancellationResult.Unavailable,
            await service.CancelAsync(
                workspace.Id, id, owner.Id,
                sessionId: sessionId));

        var events = await fixture.Db
            .WorkspaceOwnershipTransferAuditEvents
            .AsNoTracking()
            .Where(item => item.TransferId == id)
            .ToListAsync();

        Assert.Equal(2, events.Count);

        var audit = Assert.Single(events, item =>
            item.Type == WorkspaceOwnershipTransferAuditType.Cancelled);

        Assert.Equal(owner.Id, audit.ActorUserId);
        Assert.Equal(workspace.Id, audit.WorkspaceId);
        Assert.Equal(sessionId, audit.SessionId);
    }
}
