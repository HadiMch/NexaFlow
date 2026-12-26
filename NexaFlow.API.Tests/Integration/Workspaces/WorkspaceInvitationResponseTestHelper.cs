using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationDeliveryTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal sealed class WorkspaceInvitationResponseTestHelper
{
    public WorkspaceInvitationDeliveryQueueTestHelper Clock { get; } =
        new();

    public WorkspaceInvitationIssuanceTestHelper Security { get; } =
        new();

    public WorkspaceInvitationResponseService CreateService(
        AppDbContext db)
    {
        return new WorkspaceInvitationResponseService(
            db,
            new WorkspaceInvitationVerificationService(
                db,
                Security.Tokens,
                new WorkspaceInvitationRecipientVerificationService(db),
                new WorkspaceInvitationEligibilityService(db),
                Clock.Clock),
            new WorkspaceInvitationResponseLockService(db),
            new WorkspaceInvitationDeliveryCancellationService(db),
            Clock.Clock);
    }

    public (
        WorkspaceInvitation Invitation,
        WorkspaceInvitationDelivery Delivery,
        string Token) AddInvitation(
            AppDbContext db,
            Guid workspaceId,
            string ownerId,
            string recipientEmail)
    {
        var invitation = CreateInvitation(
            workspaceId, ownerId, recipientEmail);

        invitation.CreatedAt = Clock.Now.AddMinutes(-10);
        invitation.ExpiresAt = Clock.Now.AddHours(24);

        var delivery = CreateDelivery(invitation);

        var token = Security.Tokens.GenerateToken();

        invitation.TokenHash = Security.Tokens.HashToken(token);

        delivery.ProtectedToken = Security.Protector.Protect(
            invitation.Id, token);

        db.WorkspaceInvitations.Add(invitation);
        db.WorkspaceInvitationDeliveries.Add(delivery);

        return (invitation, delivery, token);
    }
}
