using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferResponseTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferResponseStateTests
{
    [Theory]
    [InlineData("expired")]
    [InlineData("future")]
    [InlineData("accepted")]
    [InlineData("declined")]
    [InlineData("cancelled")]
    public async Task UnavailableTransfer_CannotBeAccepted(
        string state)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var transfer = CreateTransfer(
            workspace.Id, owner.Id, recipient.Id);

        switch (state)
        {
            case "expired":
                transfer.CreatedAt = DateTime.UtcNow.AddDays(-2);
                transfer.ExpiresAt = DateTime.UtcNow.AddDays(-1);
                break;
            case "future":
                transfer.CreatedAt = DateTime.UtcNow.AddHours(1);
                transfer.ExpiresAt = transfer.CreatedAt.AddHours(24);
                break;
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

        var result = await CreateResponseService(fixture.Db)
            .RespondAsync(transfer.Id, recipient.Id, true);

        Assert.Equal(
            WorkspaceOwnershipTransferResponseResult.Unavailable,
            result);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == transfer.Id);

        Assert.Equal(
            transfer.ConcurrencyStamp,
            stored.ConcurrencyStamp);
    }
}
