using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferCancellationTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferCancellationEligibilityTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task IneligibleRecipient_DoesNotPreventCancellation(
        bool removed)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var issuance = await CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            issuance.Status);

        if (removed)
        {
            await fixture.Db.WorkspaceMemberships
                .Where(member =>
                    member.WorkspaceId == workspace.Id &&
                    member.UserId == recipient.Id)
                .ExecuteDeleteAsync();
        }
        else
        {
            await fixture.Db.Users
                .Where(user => user.Id == recipient.Id)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(
                        user => user.IsActive, false));
        }

        fixture.Db.ChangeTracker.Clear();

        var result = await CreateCancellationService(fixture.Db)
            .CancelAsync(
                workspace.Id,
                issuance.TransferId!.Value,
                owner.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferCancellationResult.Cancelled,
            result);

        Assert.NotNull(await fixture.Db.WorkspaceOwnershipTransfers
            .Where(item => item.Id == issuance.TransferId)
            .Select(item => item.CancelledAt)
            .SingleAsync());
    }
}
