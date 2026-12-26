using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceLifecycleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceLifecycleInvitationTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PendingWorkspace_BlocksInvitationResponse(
        bool accept)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("lifecycle-inviter");
        var recipient = await fixture.CreateUserAsync("lifecycle-target");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetRoleAsync(
            fixture, workspace.Id, owner.Id, WorkspaceRole.Owner);

        var helper = new WorkspaceInvitationResponseTestHelper();

        var (invitation, delivery, token) = helper.AddInvitation(
            fixture.Db, workspace.Id, owner.Id, recipient.Email!);

        await fixture.Db.SaveChangesAsync();

        await MarkPendingAsync(
            fixture, workspace.Id, owner.Id);

        var service = helper.CreateService(fixture.Db);

        var result = await service.RespondAsync(
            invitation.Id, recipient.Id, token, accept);

        Assert.Equal(
            WorkspaceInvitationResponseResult.InvalidInvitation,
            result);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitations
            .SingleAsync(item => item.Id == invitation.Id);

        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.DeclinedAt);

        Assert.False(await fixture.Db.WorkspaceMemberships
            .AnyAsync(item =>
                item.WorkspaceId == workspace.Id &&
                item.UserId == recipient.Id));

        var storedDelivery = await fixture.Db
            .WorkspaceInvitationDeliveries
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(
            delivery.ConcurrencyStamp,
            storedDelivery.ConcurrencyStamp);
    }
}
