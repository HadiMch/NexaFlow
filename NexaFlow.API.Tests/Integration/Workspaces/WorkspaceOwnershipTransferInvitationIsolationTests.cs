using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferResponseTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceOwnershipTransferInvitationIsolationTests
{
    [Fact]
    public async Task Acceptance_PreservesOtherWorkspaceInvitations()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        var other = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, other.Id, owner.Id);

        var helper = new WorkspaceInvitationResponseTestHelper();

        var (affected, _, _) = helper.AddInvitation(
            fixture.Db, workspace.Id, owner.Id,
            "affected@example.com");

        var (unaffected, delivery, _) = helper.AddInvitation(
            fixture.Db, other.Id, owner.Id,
            "unaffected@example.com");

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
                true);

        Assert.Equal(
            WorkspaceOwnershipTransferResponseResult.Accepted,
            result);

        Assert.NotNull(await fixture.Db.WorkspaceInvitations
            .Where(item => item.Id == affected.Id)
            .Select(item => item.RevokedAt)
            .SingleAsync());

        var stored = await fixture.Db.WorkspaceInvitations
            .AsNoTracking()
            .SingleAsync(item => item.Id == unaffected.Id);

        Assert.Null(stored.RevokedAt);
        Assert.Equal(unaffected.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        var storedDelivery = await fixture.Db.WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(delivery.Status, storedDelivery.Status);
        Assert.Equal(delivery.ProtectedToken,
            storedDelivery.ProtectedToken);
    }
}
