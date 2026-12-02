using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferPersistenceTests
{
    [Fact]
    public async Task ValidTransfer_CanBePersisted()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("transfer-owner");
        var recipient = await fixture.CreateUserAsync("transfer-recipient");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var transfer = CreateTransfer(
            workspace.Id, owner.Id, recipient.Id);

        fixture.Db.WorkspaceOwnershipTransfers.Add(transfer);
        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .SingleAsync(item => item.Id == transfer.Id);

        Assert.Equal(workspace.Id, stored.WorkspaceId);
        Assert.Equal(owner.Id, stored.RequestedByUserId);
        Assert.Equal(recipient.Id, stored.RecipientUserId);
        Assert.True(stored.ExpiresAt > stored.CreatedAt);
        Assert.NotEqual(Guid.Empty, stored.ConcurrencyStamp);
        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);
        Assert.Null(stored.CancelledAt);
    }

    [Fact]
    public async Task DifferentWorkspaces_CanHavePendingTransfers()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("transfer-multiple");
        var recipient = await fixture.CreateUserAsync("transfer-target");

        var first = await fixture.CreateWorkspaceAsync(owner);
        var second = await fixture.CreateWorkspaceAsync(owner);

        fixture.Db.WorkspaceOwnershipTransfers.AddRange(
            CreateTransfer(first.Id, owner.Id, recipient.Id),
            CreateTransfer(second.Id, owner.Id, recipient.Id));

        await fixture.Db.SaveChangesAsync();

        Assert.Equal(2, await fixture.Db.WorkspaceOwnershipTransfers
            .CountAsync(item =>
                item.WorkspaceId == first.Id ||
                item.WorkspaceId == second.Id));
    }

    [Fact]
    public async Task WorkspaceDeletion_CascadesTransferRecords()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("transfer-cascade");
        var recipient = await fixture.CreateUserAsync("transfer-target");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var transfer = CreateTransfer(
            workspace.Id, owner.Id, recipient.Id);

        fixture.Db.WorkspaceOwnershipTransfers.Add(transfer);
        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        await fixture.Db.Workspaces
            .Where(item => item.Id == workspace.Id)
            .ExecuteDeleteAsync();

        Assert.False(await fixture.Db.WorkspaceOwnershipTransfers
            .AnyAsync(item => item.Id == transfer.Id));
    }
}
