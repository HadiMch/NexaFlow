using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationDeliveryPreparationService(
    WorkspaceInvitationDeliveryLeaseService leases,
    WorkspaceInvitationDeliveryEligibilityService eligibility,
    WorkspaceInvitationTokenProtector protector,
    WorkspaceInvitationTokenService tokens,
    WorkspaceInvitationMessageFactory messages)
{
    public async Task<(
        WorkspaceInvitationDeliveryPreparationResult Result,
        EmailMessage? Message,
        DateTime? ExpiresAt)> PrepareAsync(
            WorkspaceInvitationDeliveryClaim claim,
            CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(claim);

        ct.ThrowIfCancellationRequested();

        var candidate = await eligibility
            .EligibleLease(claim.DeliveryId, claim.LeaseId)
            .AsNoTracking()
            .Where(item =>
                item.InvitationId == claim.InvitationId &&
                item.AttemptCount == claim.AttemptCount)
            .Select(item => new
            {
                item.InvitationId,
                item.ProtectedToken,
                item.Invitation.TokenHash,
                item.Invitation.RecipientEmail,
                item.Invitation.Workspace.Name,
                item.Invitation.ExpiresAt
            })
            .SingleOrDefaultAsync(ct);

        if (candidate is null)
        {
            var owned = await leases.IsOwnedAsync(
                claim.DeliveryId, claim.LeaseId, ct);

            return (
                owned
                    ? WorkspaceInvitationDeliveryPreparationResult
                        .InvitationIneligible
                    : WorkspaceInvitationDeliveryPreparationResult
                        .LeaseUnavailable,
                null,
                null);
        }

        if (!protector.TryUnprotect(
                candidate.InvitationId,
                candidate.ProtectedToken,
                out var token) ||
            !tokens.MatchesToken(token, candidate.TokenHash))
        {
            return (
                WorkspaceInvitationDeliveryPreparationResult
                    .InvalidProtectedToken,
                null,
                null);
        }

        try
        {
            var message = messages.Create(
                candidate.RecipientEmail,
                candidate.Name,
                candidate.InvitationId,
                token,
                candidate.ExpiresAt);

            return (
                WorkspaceInvitationDeliveryPreparationResult.Ready,
                message,
                candidate.ExpiresAt);
        }
        catch (ArgumentException)
        {
            return (
                WorkspaceInvitationDeliveryPreparationResult
                    .InvalidMessage,
                null,
                null);
        }
    }
}
