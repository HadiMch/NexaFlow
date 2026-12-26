using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationIssuanceReplacementTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task Replacement_RevokesPreviousInvitationAndDelivery(
        bool expired,
        bool processing)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("issuance-replace");
        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var previous = CreateInvitation(
            workspace.Id, owner.Id);

        previous.CreatedAt = expired
            ? DateTime.UtcNow.AddDays(-2)
            : DateTime.UtcNow.AddMinutes(-10);

        previous.ExpiresAt =
            previous.CreatedAt.AddHours(24);

        var delivery = CreateDelivery(previous);

        if (processing)
        {
            MarkProcessing(delivery);
        }

        fixture.Db.WorkspaceInvitations.Add(previous);
        fixture.Db.WorkspaceInvitationDeliveries.Add(delivery);

        await fixture.Db.SaveChangesAsync();

        fixture.Db.ChangeTracker.Clear();

        var service = new WorkspaceInvitationIssuanceTestHelper()
            .CreateService(fixture.Db, maximumPending: 1);

        var result = await service.IssueAsync(
            workspace.Id,
            owner.Id,
            previous.RecipientEmail);

        Assert.Equal(
            WorkspaceInvitationIssuanceResult.Created,
            result);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitations
            .SingleAsync(item => item.Id == previous.Id);

        Assert.NotNull(stored.RevokedAt);

        var cancelled = await fixture.Db.WorkspaceInvitationDeliveries
            .SingleAsync(item =>
                item.InvitationId == previous.Id);

        Assert.Equal(
            WorkspaceInvitationDeliveryStatus.Cancelled,
            cancelled.Status);

        Assert.Null(cancelled.ProtectedToken);
        Assert.Null(cancelled.LeaseId);
        Assert.Null(cancelled.LeaseExpiresAt);
        Assert.NotNull(cancelled.CancelledAt);

        var replacement = await fixture.Db.WorkspaceInvitations
            .SingleAsync(item =>
                item.WorkspaceId == workspace.Id &&
                item.Id != previous.Id);

        Assert.NotEqual(stored.TokenHash, replacement.TokenHash);
        Assert.Null(replacement.RevokedAt);

        Assert.True(await fixture.Db.WorkspaceInvitationDeliveries
            .AnyAsync(item =>
                item.InvitationId == replacement.Id &&
                item.Status ==
                    WorkspaceInvitationDeliveryStatus.Pending));
    }
}
