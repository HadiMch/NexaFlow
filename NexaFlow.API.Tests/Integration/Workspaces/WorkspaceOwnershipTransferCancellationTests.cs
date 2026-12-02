using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferCancellationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Owner_CanCancelUnresolvedTransfer(bool expired)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var transfer = CreateTransfer(
            workspace.Id, owner.Id, recipient.Id);

        if (expired)
        {
            transfer.CreatedAt = DateTime.UtcNow.AddDays(-2);
            transfer.ExpiresAt = DateTime.UtcNow.AddDays(-1);
        }

        fixture.Db.WorkspaceOwnershipTransfers.Add(transfer);
        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var service =
            WorkspaceOwnershipTransferCancellationTestHelper.CreateCancellationService(fixture.Db);

        var result = await service.CancelAsync(
            workspace.Id, transfer.Id, owner.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferCancellationResult.Cancelled,
            result);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == transfer.Id);

        Assert.NotNull(stored.CancelledAt);
        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);

        Assert.NotEqual(
            transfer.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        var replay = await service.CancelAsync(
            workspace.Id, transfer.Id, owner.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferCancellationResult.Unavailable,
            replay);

        var replacement = await CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            replacement.Status);
    }
}
