using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferResponseTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferMembershipInvalidationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RemovedRecipient_CannotReuseTransfer(
        bool rejoin)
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

        var id = issuance.TransferId!.Value;

        Assert.True(await new WorkspaceMembershipService(fixture.Db, TimeProvider.System)
            .RemoveMemberAsync(
                workspace.Id, owner.Id, recipient.Id, default));

        if (rejoin)
        {
            fixture.Db.WorkspaceMemberships.Add(
                new WorkspaceMembership
                {
                    WorkspaceId = workspace.Id,
                    UserId = recipient.Id,
                    Role = WorkspaceRole.Member,
                    CreatedAt = DateTime.UtcNow
                });

            await fixture.Db.SaveChangesAsync();
            fixture.Db.ChangeTracker.Clear();
        }

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == id);

        Assert.NotNull(stored.CancelledAt);
        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);

        Assert.Equal(
            WorkspaceOwnershipTransferResponseResult.Unavailable,
            await CreateResponseService(fixture.Db)
                .RespondAsync(id, recipient.Id, true));

        Assert.Equal(owner.Id,
            await fixture.Db.WorkspaceMemberships
                .Where(member =>
                    member.WorkspaceId == workspace.Id &&
                    member.Role == WorkspaceRole.Owner)
                .Select(member => member.UserId)
                .SingleAsync());

        if (rejoin)
        {
            var replacement = await CreateService(fixture.Db)
                .IssueAsync(workspace.Id, owner.Id, recipient.Id);

            Assert.Equal(
                WorkspaceOwnershipTransferIssuanceStatus.Created,
                replacement.Status);

            Assert.NotEqual(id, replacement.TransferId);
        }
    }
}
