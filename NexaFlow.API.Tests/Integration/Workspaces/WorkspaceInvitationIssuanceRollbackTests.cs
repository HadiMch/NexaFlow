using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationIssuanceRollbackTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FailedReplacement_PreservesPreviousInvitation(
        bool processing)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "invitation-rollback");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var previous = CreateInvitation(workspace.Id, owner.Id);

        previous.CreatedAt = DateTime.UtcNow.AddMinutes(-10);
        previous.ExpiresAt = previous.CreatedAt.AddHours(24);

        var delivery = CreateDelivery(previous);

        if (processing)
        {
            MarkProcessing(delivery);
        }

        fixture.Db.WorkspaceInvitations.Add(previous);
        fixture.Db.WorkspaceInvitationDeliveries.Add(delivery);

        await fixture.Db.SaveChangesAsync();

        await fixture.Db.Entry(previous).ReloadAsync();
        await fixture.Db.Entry(delivery).ReloadAsync();

        var interceptor =
            new WorkspaceInvitationIssuanceFailureInterceptor();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        await using var failingDb = new AppDbContext(options);

        var service = new WorkspaceInvitationIssuanceTestHelper()
            .CreateService(failingDb);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.IssueAsync(
                workspace.Id,
                owner.Id,
                previous.RecipientEmail));

        Assert.Equal(
            "Simulated invitation delivery persistence failure.",
            exception.Message);

        Assert.True(interceptor.Triggered);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitations
            .SingleAsync(item => item.WorkspaceId == workspace.Id);

        Assert.Equal(previous.Id, stored.Id);
        Assert.Equal(previous.TokenHash, stored.TokenHash);
        Assert.Equal(previous.ConcurrencyStamp, stored.ConcurrencyStamp);
        Assert.Null(stored.RevokedAt);

        var storedDelivery = await fixture.Db.WorkspaceInvitationDeliveries
            .SingleAsync(item => item.InvitationId == previous.Id);

        Assert.Equal(delivery.Id, storedDelivery.Id);
        Assert.Equal(delivery.Status, storedDelivery.Status);
        Assert.Equal(delivery.ProtectedToken, storedDelivery.ProtectedToken);
        Assert.Equal(delivery.LeaseId, storedDelivery.LeaseId);
        Assert.Equal(delivery.LeaseExpiresAt, storedDelivery.LeaseExpiresAt);
        Assert.Equal(delivery.ConcurrencyStamp, storedDelivery.ConcurrencyStamp);
        Assert.Equal(delivery.AttemptCount, storedDelivery.AttemptCount);
        Assert.Null(storedDelivery.CancelledAt);

        Assert.Equal(1, await fixture.Db.WorkspaceInvitationDeliveries
            .CountAsync(item =>
                item.Invitation.WorkspaceId == workspace.Id));
    }
}
