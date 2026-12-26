using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Workspaces;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal sealed class WorkspaceInvitationDeliveryQueueTestHelper
{
    public DateTime Now { get; } = new DateTime(
        DateTime.UtcNow.Ticks / TimeSpan.TicksPerSecond *
        TimeSpan.TicksPerSecond,
        DateTimeKind.Utc);

    public TimeProvider Clock => new FixedClock(Now);

    public WorkspaceInvitationDeliveryClaimService CreateClaims(
        AppDbContext db,
        int maxAttempts = 5)
    {
        return new WorkspaceInvitationDeliveryClaimService(
            db,
            Clock,
            Microsoft.Extensions.Options.Options.Create(
                new WorkspaceInvitationDeliveryOptions
                {
                    MaxAttempts = maxAttempts
                }));
    }

    public WorkspaceInvitationDeliveryLeaseService CreateLeases(
        AppDbContext db)
    {
        return new WorkspaceInvitationDeliveryLeaseService(
            db, Clock);
    }

    public WorkspaceInvitationDelivery AddDelivery(
        AppDbContext db,
        Guid workspaceId,
        string ownerId)
    {
        var invitation = CreateInvitation(
            workspaceId,
            ownerId,
            $"{Guid.NewGuid():N}@example.com");

        invitation.CreatedAt = Now.AddMinutes(-10);
        invitation.ExpiresAt = Now.AddHours(24);

        var delivery = CreateDelivery(invitation);

        db.WorkspaceInvitations.Add(invitation);
        db.WorkspaceInvitationDeliveries.Add(delivery);

        return delivery;
    }

    private sealed class FixedClock(DateTime now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            return new DateTimeOffset(now);
        }
    }
}
