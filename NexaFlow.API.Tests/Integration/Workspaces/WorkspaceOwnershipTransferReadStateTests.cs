using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferReadStateTests
{
    [Theory]
    [InlineData("accepted")]
    [InlineData("declined")]
    [InlineData("cancelled")]
    public async Task TerminalTransfer_IsNotReturned(string state)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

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
        fixture.Db.ChangeTracker.Clear();

        var service = new WorkspaceOwnershipTransferReadService(
            fixture.Db, TimeProvider.System);

        Assert.Null(await service.GetAsync(
            workspace.Id, owner.Id));

        Assert.Null(await service.GetAsync(
            workspace.Id, recipient.Id));
    }
}
