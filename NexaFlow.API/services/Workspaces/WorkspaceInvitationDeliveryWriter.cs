using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Workspaces;

public sealed class WorkspaceInvitationDeliveryWriter(
    AppDbContext db,
    WorkspaceInvitationTokenService tokens,
    WorkspaceInvitationTokenProtector protector,
    TimeProvider timeProvider)
{
    public WorkspaceInvitationDelivery Enqueue(
        WorkspaceInvitation invitation,
        string token)
    {
        ArgumentNullException.ThrowIfNull(invitation);

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "An active database transaction is required.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (invitation.Id == Guid.Empty ||
            invitation.WorkspaceId == Guid.Empty ||
            invitation.CreatedAt > now ||
            invitation.ExpiresAt <= now ||
            invitation.AcceptedAt is not null ||
            invitation.DeclinedAt is not null ||
            invitation.RevokedAt is not null)
        {
            throw new InvalidOperationException(
                "The invitation is not eligible for delivery.");
        }

        if (!tokens.MatchesToken(
                token, invitation.TokenHash))
        {
            throw new ArgumentException(
                "The token does not match the invitation.",
                nameof(token));
        }

        var delivery = new WorkspaceInvitationDelivery
        {
            InvitationId = invitation.Id,
            ProtectedToken = protector.Protect(
                invitation.Id, token),
            Status = WorkspaceInvitationDeliveryStatus.Pending,
            CreatedAt = now,
            NextAttemptAt = now
        };

        db.WorkspaceInvitationDeliveries.Add(delivery);

        return delivery;
    }
}
