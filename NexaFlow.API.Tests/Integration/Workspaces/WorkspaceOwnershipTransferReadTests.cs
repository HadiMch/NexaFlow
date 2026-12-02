using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferReadTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Read_RestrictsTransferVisibility(bool expired)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var outsider = await fixture.CreateUserAsync("outsider");
        var admin = await fixture.CreateUserAsync("unrelated-admin");

        fixture.Db.WorkspaceMemberships.Add(
            new WorkspaceMembership
            {
                WorkspaceId = workspace.Id,
                UserId = admin.Id,
                Role = WorkspaceRole.Admin
            });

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

        var service = new WorkspaceOwnershipTransferReadService(
            fixture.Db, TimeProvider.System);

        var outgoing = await service.GetAsync(
            workspace.Id, owner.Id);

        Assert.NotNull(outgoing);
        Assert.Equal(transfer.Id, outgoing.Id);
        Assert.Equal(workspace.Id, outgoing.WorkspaceId);
        Assert.Equal(expired, outgoing.IsExpired);

        var incoming = await service.GetAsync(
            workspace.Id, recipient.Id);

        if (expired)
        {
            Assert.Null(incoming);
        }
        else
        {
            Assert.NotNull(incoming);
            Assert.Equal(transfer.Id, incoming.Id);
        }

        Assert.Null(await service.GetAsync(
            workspace.Id, outsider.Id));

        Assert.Null(await service.GetAsync(
            workspace.Id, admin.Id));

        Assert.Null(await service.GetAsync(
            Guid.NewGuid(), owner.Id));
    }
}
