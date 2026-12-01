using Microsoft.AspNetCore.DataProtection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Integration.Workspaces;

internal static class WorkspaceInvitationDeliveryTestHelper
{
    public static WorkspaceInvitationDelivery CreateDelivery(
        WorkspaceInvitation invitation)
    {
        var tokens = new WorkspaceInvitationTokenService(
            new AccountVerificationTokenService());

        var protector = new WorkspaceInvitationTokenProtector(
            new EphemeralDataProtectionProvider(),
            tokens);

        var token = tokens.GenerateToken();

        invitation.TokenHash = tokens.HashToken(token);

        return new WorkspaceInvitationDelivery
        {
            InvitationId = invitation.Id,
            ProtectedToken = protector.Protect(
                invitation.Id, token),
            CreatedAt = invitation.CreatedAt,
            NextAttemptAt = invitation.CreatedAt
        };
    }

    public static void MarkProcessing(
        WorkspaceInvitationDelivery delivery)
    {
        delivery.Status =
            WorkspaceInvitationDeliveryStatus.Processing;

        delivery.AttemptCount = 1;
        delivery.LastAttemptAt =
            delivery.CreatedAt.AddSeconds(1);

        delivery.LeaseId = Guid.NewGuid();

        delivery.LeaseExpiresAt =
            delivery.LastAttemptAt.Value.AddMinutes(3);
    }
}
