using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferMembershipClockTests
{
    [Theory]
    [InlineData(-30)]
    [InlineData(0)]
    [InlineData(30)]
    public async Task RecipientRemoval_UsesConfiguredClock(
        int offsetMinutes)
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

        var transfer = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == issuance.TransferId);

        var configuredTime =
            transfer.CreatedAt.AddMinutes(offsetMinutes);

        var expectedTime = configuredTime < transfer.CreatedAt
            ? transfer.CreatedAt
            : configuredTime;

        var clock = new FixedTimeProvider(
            new DateTimeOffset(configuredTime));

        var service = new WorkspaceMembershipService(
            fixture.Db, clock);

        Assert.True(await service.RemoveMemberAsync(
            workspace.Id,
            owner.Id,
            recipient.Id,
            default));

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == transfer.Id);

        var audit = await fixture.Db
            .WorkspaceOwnershipTransferAuditEvents
            .AsNoTracking()
            .SingleAsync(item =>
                item.TransferId == transfer.Id &&
                item.Type ==
                    WorkspaceOwnershipTransferAuditType.RecipientRemoved);

        Assert.Equal(expectedTime, stored.CancelledAt);
        Assert.Equal(expectedTime, audit.OccurredAt);
        Assert.Equal(owner.Id, audit.ActorUserId);
        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);
    }

    private sealed class FixedTimeProvider(
        DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
