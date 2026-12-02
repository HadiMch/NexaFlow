using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferIssuanceTransactionTests
{
    [Fact]
    public async Task ExistingTransaction_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        await using var transaction =
            await fixture.Db.Database.BeginTransactionAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService(fixture.Db).IssueAsync(
                workspace.Id, owner.Id, recipient.Id));

        Assert.False(await fixture.Db.WorkspaceOwnershipTransfers
            .AnyAsync(item => item.WorkspaceId == workspace.Id));

        await transaction.RollbackAsync();
    }

    [Fact]
    public async Task UnrelatedTrackedChanges_AreRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        fixture.Db.Workspaces.Add(new Workspace
        {
            Name = "Unrelated unsaved workspace"
        });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateService(fixture.Db).IssueAsync(
                workspace.Id, owner.Id, recipient.Id));

        Assert.True(fixture.Db.ChangeTracker.HasChanges());

        fixture.Db.ChangeTracker.Clear();

        Assert.False(await fixture.Db.WorkspaceOwnershipTransfers
            .AnyAsync(item => item.WorkspaceId == workspace.Id));
    }
}
