using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferCancellationTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferCancellationAuditTimeTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CancellationAudit_MatchesPersistedTimestamp(
        bool futureCreation)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var transfer = CreateTransfer(
            workspace.Id, owner.Id, recipient.Id);

        if (futureCreation)
        {
            transfer.CreatedAt = DateTime.UtcNow.AddMinutes(10);
            transfer.ExpiresAt = transfer.CreatedAt.AddHours(24);
        }

        fixture.Db.WorkspaceOwnershipTransfers.Add(transfer);

        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        var result = await CreateCancellationService(fixture.Db)
            .CancelAsync(workspace.Id, transfer.Id, owner.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferCancellationResult.Cancelled,
            result);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == transfer.Id);

        var audit = await fixture.Db.WorkspaceOwnershipTransferAuditEvents
            .AsNoTracking()
            .SingleAsync(item =>
                item.TransferId == transfer.Id &&
                item.Type == WorkspaceOwnershipTransferAuditType.Cancelled);

        Assert.NotNull(stored.CancelledAt);
        Assert.Equal(stored.CancelledAt!.Value, audit.OccurredAt);
        Assert.True(audit.OccurredAt >= stored.CreatedAt);

        if (futureCreation)
        {
            Assert.Equal(stored.CreatedAt, audit.OccurredAt);
        }
    }
}
