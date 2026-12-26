using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

internal static class AccountRegistrationCleanupEligibility
{
    internal static IQueryable<ApplicationUser> Query(
        AppDbContext db,
        DateTime now,
        int retentionHours)
    {
        var cutoff = now.AddHours(-retentionHours);

        return db.Users.Where(user =>
            user.IsActive &&
            !user.EmailConfirmed &&
            !user.TwoFactorEnabled &&
            user.LastLoginAt == null &&
            user.CreatedAt <= cutoff &&
            user.Email != null &&
            user.NormalizedEmail != null &&
            user.SecurityStamp != null &&

            db.PendingAccountRegistrations.Any(item =>
                item.UserId == user.Id &&
                item.Email == user.Email &&
                item.NormalizedEmail == user.NormalizedEmail &&
                item.SecurityStamp == user.SecurityStamp &&
                item.CreatedAt <= now &&
                item.ConsumedAt == null) &&

            !db.PendingAccountRegistrations.Any(item =>
                item.UserId == user.Id &&
                (item.ConsumedAt != null ||
                 item.CreatedAt > now ||
                 (item.CancelledAt == null &&
                  item.ExpiresAt > now))) &&

            !db.WorkspaceMemberships.Any(item =>
                item.UserId == user.Id) &&

            !db.AccountSessions.Any(item =>
                item.UserId == user.Id) &&

            !db.AccountSecurityEvents.Any(item =>
                item.UserId == user.Id) &&

            !db.PendingEmailChanges.Any(item =>
                item.UserId == user.Id) &&

            !db.PendingPasswordResets.Any(item =>
                item.UserId == user.Id) &&

            !db.AccountSecurityNotifications.Any(item =>
                item.UserId == user.Id) &&

            !db.WorkspaceInvitations.Any(item =>
                item.InvitedByUserId == user.Id ||
                item.AcceptedByUserId == user.Id) &&

            !db.WorkspaceOwnershipTransfers.Any(item =>
                item.RequestedByUserId == user.Id ||
                item.RecipientUserId == user.Id) &&

            !db.WorkspaceOwnershipTransferAuditEvents.Any(item =>
                item.ActorUserId == user.Id) &&

            !db.AccountRegistrationDeliveries.Any(item =>
                item.Registration.UserId == user.Id &&
                item.Status == AccountRegistrationDeliveryStatus.Processing &&
                item.LeaseExpiresAt > now) &&

            !db.UserRoles.Any(item =>
                item.UserId == user.Id) &&

            !db.UserClaims.Any(item =>
                item.UserId == user.Id) &&

            !db.UserLogins.Any(item =>
                item.UserId == user.Id) &&

            !db.UserTokens.Any(item =>
                item.UserId == user.Id));
    }
}
