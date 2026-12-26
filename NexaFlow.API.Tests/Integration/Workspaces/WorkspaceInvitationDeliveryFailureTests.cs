using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

[Collection("Workspace invitation delivery queue")]
public sealed class WorkspaceInvitationDeliveryFailureTests
{
    [Theory]
    [InlineData("retry", WorkspaceInvitationDeliveryStatus.Pending)]
    [InlineData("permanent", WorkspaceInvitationDeliveryStatus.Failed)]
    [InlineData("exhausted", WorkspaceInvitationDeliveryStatus.Failed)]
    [InlineData("expiration", WorkspaceInvitationDeliveryStatus.Failed)]
    [InlineData("revoked", WorkspaceInvitationDeliveryStatus.Cancelled)]
    [InlineData("declined", WorkspaceInvitationDeliveryStatus.Cancelled)]
    [InlineData("accepted", WorkspaceInvitationDeliveryStatus.Cancelled)]
    public async Task Failure_ProducesExpectedState(
        string scenario,
        WorkspaceInvitationDeliveryStatus expected)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("delivery-failure");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var helper = new WorkspaceInvitationDeliveryQueueTestHelper();

        var delivery = helper.AddDelivery(
            fixture.Db, workspace.Id, owner.Id);

        var invitation = fixture.Db.ChangeTracker
            .Entries<WorkspaceInvitation>()
            .Single(entry =>
                entry.Entity.Id == delivery.InvitationId)
            .Entity;

        if (scenario == "expiration")
        {
            invitation.ExpiresAt = helper.Now.AddSeconds(15);
        }

        await fixture.Db.SaveChangesAsync();

        var maxAttempts = scenario == "exhausted" ? 1 : 5;

        var claim = await helper.CreateClaims(
                fixture.Db, maxAttempts)
            .ClaimNextAsync();

        Assert.NotNull(claim);

        switch (scenario)
        {
            case "revoked":
                invitation.RevokedAt = helper.Now;
                break;

            case "declined":
                invitation.DeclinedAt = helper.Now;
                break;

            case "accepted":
                invitation.AcceptedAt = helper.Now;
                invitation.AcceptedByUserId = owner.Id;
                break;
        }

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var options = Microsoft.Extensions.Options.Options.Create(
            new WorkspaceInvitationDeliveryOptions
            {
                MaxAttempts = maxAttempts
            });

        var failures =
            new WorkspaceInvitationDeliveryFailureService(
                helper.CreateLeases(fixture.Db),
                new WorkspaceInvitationRetryDelayCalculator(options),
                options,
                helper.Clock);

        Assert.True(await failures.FailAsync(
            claim.DeliveryId,
            claim.LeaseId,
            permanent: scenario == "permanent"));

        var stored = await fixture.Db.WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(expected, stored.Status);
        Assert.Equal(1, stored.AttemptCount);
        Assert.Null(stored.LeaseId);
        Assert.Null(stored.LeaseExpiresAt);
        Assert.Null(stored.DeliveredAt);

        if (expected == WorkspaceInvitationDeliveryStatus.Pending)
        {
            Assert.Equal(
                helper.Now.AddSeconds(30),
                stored.NextAttemptAt);

            Assert.Equal(delivery.ProtectedToken, stored.ProtectedToken);
            Assert.Null(stored.FailedAt);
            Assert.Null(stored.CancelledAt);
        }
        else
        {
            Assert.Null(stored.ProtectedToken);

            if (expected == WorkspaceInvitationDeliveryStatus.Failed)
            {
                Assert.Equal(helper.Now, stored.FailedAt);
                Assert.Null(stored.CancelledAt);
            }
            else
            {
                Assert.Equal(helper.Now, stored.CancelledAt);
                Assert.Null(stored.FailedAt);
            }
        }

        Assert.False(await failures.FailAsync(
            claim.DeliveryId,
            claim.LeaseId,
            permanent: false));
    }
}
