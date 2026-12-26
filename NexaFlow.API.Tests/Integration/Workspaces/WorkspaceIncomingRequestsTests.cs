using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceIncomingRequestsTests
{
    [Fact]
    public async Task PendingTransfer_IsVisibleOnlyToRecipient()
    {
        await using var fixture = new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var outsider = await fixture.CreateUserAsync(
            "incoming-request-outsider");

        await fixture.Db.Users
            .Where(user => user.Id == recipient.Id)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(user => user.EmailConfirmed, true));

        fixture.Db.ChangeTracker.Clear();

        var issuance = await CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            issuance.Status);

        var service = new WorkspaceIncomingRequestsService(
            fixture.Db, TimeProvider.System);

        var request = Assert.Single(await service.ListAsync(
            recipient.Id, CancellationToken.None));

        Assert.Equal(issuance.TransferId!.Value, request.Id);
        Assert.Equal(workspace.Id, request.WorkspaceId);
        Assert.Equal(workspace.Name, request.WorkspaceName);
        Assert.Equal("OwnershipTransfer", request.Type);

        Assert.Empty(await service.ListAsync(
            owner.Id, CancellationToken.None));

        Assert.Empty(await service.ListAsync(
            outsider.Id, CancellationToken.None));

        await fixture.Db.WorkspaceOwnershipTransfers
            .Where(item => item.Id == request.Id)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(
                    item => item.CancelledAt,
                    (DateTime?)DateTime.UtcNow));

        Assert.Empty(await service.ListAsync(
            recipient.Id, CancellationToken.None));
    }
}