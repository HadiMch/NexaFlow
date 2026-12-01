using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationResponseRollbackTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MembershipFailure_RollsBackInvitationConsumption(
        bool processing)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "response-rollback-owner");

        var recipient = await fixture.CreateUserAsync(
            "response-rollback-recipient");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var helper = new WorkspaceInvitationResponseTestHelper();

        var (invitation, delivery, token) = helper.AddInvitation(
            fixture.Db,
            workspace.Id,
            owner.Id,
            recipient.Email!);

        if (processing)
        {
            MarkProcessing(delivery);
        }

        await fixture.Db.SaveChangesAsync();

        await fixture.Db.Entry(invitation).ReloadAsync();
        await fixture.Db.Entry(delivery).ReloadAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(
                new WorkspaceInvitationResponseFailureInterceptor())
            .Options;

        await using var failingDb = new AppDbContext(options);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => helper.CreateService(failingDb).RespondAsync(
                invitation.Id, recipient.Id, token, true));

        Assert.Equal(
            "Simulated invitation membership persistence failure.",
            exception.Message);

        Assert.False(failingDb.ChangeTracker.HasChanges());

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitations
            .AsNoTracking()
            .SingleAsync(item => item.Id == invitation.Id);

        Assert.Equal(invitation.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Equal(invitation.TokenHash, stored.TokenHash);

        Assert.Null(stored.AcceptedAt);
        Assert.Null(stored.AcceptedByUserId);
        Assert.Null(stored.DeclinedAt);

        var storedDelivery = await fixture.Db
            .WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(delivery.Status, storedDelivery.Status);
        Assert.Equal(delivery.ProtectedToken,
            storedDelivery.ProtectedToken);
        Assert.Equal(delivery.ConcurrencyStamp,
            storedDelivery.ConcurrencyStamp);
        Assert.Equal(delivery.LeaseId, storedDelivery.LeaseId);

        Assert.False(await fixture.Db.WorkspaceMemberships
            .AnyAsync(item =>
                item.WorkspaceId == workspace.Id &&
                item.UserId == recipient.Id));

        Assert.Equal(
            WorkspaceInvitationResponseResult.Accepted,
            await helper.CreateService(fixture.Db).RespondAsync(
                invitation.Id, recipient.Id, token, true));
    }
}
