using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferIssuancePendingTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UnresolvedTransfer_PreventsSecondRequest(
        bool expired)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var existing = CreateTransfer(
            workspace.Id, owner.Id, recipient.Id);

        if (expired)
        {
            existing.CreatedAt = DateTime.UtcNow.AddDays(-2);
            existing.ExpiresAt = DateTime.UtcNow.AddDays(-1);
        }

        fixture.Db.WorkspaceOwnershipTransfers.Add(existing);

        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        var result = await CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.PendingTransferExists,
            result.Status);

        Assert.Null(result.TransferId);

        Assert.Equal(1,
            await fixture.Db.WorkspaceOwnershipTransfers
                .CountAsync(item => item.WorkspaceId == workspace.Id));
    }

    [Theory]
    [InlineData("declined")]
    [InlineData("cancelled")]
    public async Task ResolvedTransfer_AllowsNewRequest(
        string state)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var existing = CreateTransfer(
            workspace.Id, owner.Id, recipient.Id);

        if (state == "declined")
        {
            existing.DeclinedAt = existing.CreatedAt;
        }
        else
        {
            existing.CancelledAt = existing.CreatedAt;
        }

        fixture.Db.WorkspaceOwnershipTransfers.Add(existing);

        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        var result = await CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            result.Status);

        Assert.NotEqual(existing.Id, result.TransferId);

        Assert.Equal(2,
            await fixture.Db.WorkspaceOwnershipTransfers
                .CountAsync(item => item.WorkspaceId == workspace.Id));
    }
}
