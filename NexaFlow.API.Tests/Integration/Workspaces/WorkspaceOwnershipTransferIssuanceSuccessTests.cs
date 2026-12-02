using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferIssuanceSuccessTests
{
    [Theory]
    [InlineData(WorkspaceRole.Member)]
    [InlineData(WorkspaceRole.Admin)]
    public async Task EligibleRecipient_CreatesPendingTransfer(
        WorkspaceRole recipientRole)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture, recipientRole);

        var service = CreateService(fixture.Db);

        var result = await service.IssueAsync(
            workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            result.Status);

        Assert.NotNull(result.TransferId);
        Assert.NotNull(result.ExpiresAt);

        var stored = await fixture.Db.WorkspaceOwnershipTransfers
            .AsNoTracking()
            .SingleAsync(item => item.Id == result.TransferId);

        Assert.Equal(workspace.Id, stored.WorkspaceId);
        Assert.Equal(owner.Id, stored.RequestedByUserId);
        Assert.Equal(recipient.Id, stored.RecipientUserId);
        Assert.Equal(TimeSpan.FromHours(24),
            stored.ExpiresAt - stored.CreatedAt);

        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);
        Assert.Null(stored.CancelledAt);

        var memberships = await fixture.Db.WorkspaceMemberships
            .AsNoTracking()
            .Where(member => member.WorkspaceId == workspace.Id)
            .ToListAsync();

        Assert.Equal(WorkspaceRole.Owner,
            memberships.Single(member =>
                member.UserId == owner.Id).Role);

        Assert.Equal(recipientRole,
            memberships.Single(member =>
                member.UserId == recipient.Id).Role);
    }
}
