using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;
using Npgsql;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferUniquenessTests
{
    [Fact]
    public async Task SecondPendingTransfer_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("transfer-unique");
        var first = await fixture.CreateUserAsync("transfer-first");
        var second = await fixture.CreateUserAsync("transfer-second");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        fixture.Db.WorkspaceOwnershipTransfers.Add(
            CreateTransfer(workspace.Id, owner.Id, first.Id));

        await fixture.Db.SaveChangesAsync();

        fixture.Db.WorkspaceOwnershipTransfers.Add(
            CreateTransfer(workspace.Id, owner.Id, second.Id));

        var error = await Assert.ThrowsAsync<DbUpdateException>(
            () => fixture.Db.SaveChangesAsync());

        fixture.Db.ChangeTracker.Clear();

        var postgres = Assert.IsType<PostgresException>(
            error.InnerException);

        Assert.Equal(PostgresErrorCodes.UniqueViolation,
            postgres.SqlState);

        Assert.Equal(
            "UX_WorkspaceOwnershipTransfers_PendingWorkspace",
            postgres.ConstraintName);
    }

    [Theory]
    [InlineData("accepted")]
    [InlineData("declined")]
    [InlineData("cancelled")]
    public async Task TerminalTransfer_AllowsReplacement(
        string state)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("transfer-replace");
        var recipient = await fixture.CreateUserAsync("transfer-target");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var transfer = CreateTransfer(
            workspace.Id, owner.Id, recipient.Id);

        switch (state)
        {
            case "accepted":
                transfer.AcceptedAt = transfer.CreatedAt;
                break;
            case "declined":
                transfer.DeclinedAt = transfer.CreatedAt;
                break;
            case "cancelled":
                transfer.CancelledAt = transfer.CreatedAt;
                break;
        }

        fixture.Db.WorkspaceOwnershipTransfers.Add(transfer);
        await fixture.Db.SaveChangesAsync();

        fixture.Db.WorkspaceOwnershipTransfers.Add(
            CreateTransfer(workspace.Id, owner.Id, recipient.Id));

        await fixture.Db.SaveChangesAsync();

        Assert.Equal(2, await fixture.Db.WorkspaceOwnershipTransfers
            .CountAsync(item => item.WorkspaceId == workspace.Id));
    }
}
