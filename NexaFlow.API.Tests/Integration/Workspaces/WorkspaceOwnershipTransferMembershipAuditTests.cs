using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferMembershipAuditTests
{
    [Fact]
    public async Task RecipientRemoval_RecordsActualActor()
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

        Assert.True(await new WorkspaceMembershipService(fixture.Db, TimeProvider.System)
            .RemoveMemberAsync(
                workspace.Id, owner.Id, recipient.Id, default));

        var events = await fixture.Db
            .WorkspaceOwnershipTransferAuditEvents
            .AsNoTracking()
            .Where(item =>
                item.TransferId == issuance.TransferId)
            .ToListAsync();

        Assert.Equal(2, events.Count);

        var audit = Assert.Single(events, item =>
            item.Type ==
                WorkspaceOwnershipTransferAuditType.RecipientRemoved);

        Assert.Equal(owner.Id, audit.ActorUserId);
        Assert.Equal(workspace.Id, audit.WorkspaceId);
        Assert.Null(audit.SessionId);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == issuance.TransferId);

        Assert.Equal(stored.CancelledAt, audit.OccurredAt);
    }
}
