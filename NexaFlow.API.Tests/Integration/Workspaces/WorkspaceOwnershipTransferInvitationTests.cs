using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferResponseTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferInvitationTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Response_ReconcilesPendingInvitations(
        bool accept)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var helper = new WorkspaceInvitationResponseTestHelper();

        var (invitation, delivery, _) = helper.AddInvitation(
            fixture.Db, workspace.Id, owner.Id,
            "pending@example.com");

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var issuance = await CreateService(fixture.Db)
            .IssueAsync(workspace.Id, owner.Id, recipient.Id);

        Assert.Equal(
            WorkspaceOwnershipTransferIssuanceStatus.Created,
            issuance.Status);

        var result = await CreateResponseService(fixture.Db)
            .RespondAsync(
                issuance.TransferId!.Value,
                recipient.Id,
                accept);

        Assert.Equal(
            accept
                ? WorkspaceOwnershipTransferResponseResult.Accepted
                : WorkspaceOwnershipTransferResponseResult.Declined,
            result);

        var stored = await fixture.Db.WorkspaceInvitations
            .AsNoTracking()
            .SingleAsync(item => item.Id == invitation.Id);

        var storedDelivery = await fixture.Db.WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        if (accept)
        {
            Assert.NotNull(stored.RevokedAt);
            Assert.Equal(
                WorkspaceInvitationDeliveryStatus.Cancelled,
                storedDelivery.Status);
            Assert.Null(storedDelivery.ProtectedToken);
            Assert.Null(storedDelivery.LeaseId);
            Assert.Null(storedDelivery.LeaseExpiresAt);
        }
        else
        {
            Assert.Null(stored.RevokedAt);
            Assert.Equal(delivery.Status, storedDelivery.Status);
            Assert.Equal(delivery.ProtectedToken,
                storedDelivery.ProtectedToken);
        }
    }
}
