using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferIssuanceIsolationTests
{
    [Fact]
    public async Task PendingTransfer_DoesNotBlockOtherWorkspace()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var first = await CreateParticipantsAsync(fixture);
        var second = await CreateParticipantsAsync(fixture);

        var service = CreateService(fixture.Db);

        var firstResult = await service.IssueAsync(
            first.Workspace.Id,
            first.Owner.Id,
            first.Recipient.Id);

        var secondResult = await service.IssueAsync(
            second.Workspace.Id,
            second.Owner.Id,
            second.Recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            firstResult.Status);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            secondResult.Status);

        Assert.NotEqual(
            firstResult.TransferId,
            secondResult.TransferId);
    }

    [Fact]
    public async Task OtherWorkspaceRecipient_IsRejected()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var first = await CreateParticipantsAsync(fixture);
        var second = await CreateParticipantsAsync(fixture);

        var result = await CreateService(fixture.Db)
            .IssueAsync(
                first.Workspace.Id,
                first.Owner.Id,
                second.Recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Forbidden,
            result.Status);

        Assert.False(await fixture.Db.WorkspaceOwnershipTransfers
            .AnyAsync(item =>
                item.WorkspaceId == first.Workspace.Id));
    }
}
