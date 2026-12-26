using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

public sealed class AccountSecurityNotificationProcessor(
    AccountSecurityNotificationClaimService claims,
    AccountSecurityNotificationLeaseService leases,
    AccountSecurityNotificationCompletionService completion,
    AccountSecurityNotificationFailureService failures,
    AccountSecurityNotificationMessageFactory messages,
    IEmailSender sender,
    TimeProvider timeProvider,
    ILogger<AccountSecurityNotificationProcessor> logger,
    AppDbContext db)
{
    public async Task<AccountSecurityNotificationProcessingResult>
        ProcessNextAsync(
            CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var claim = await claims.ClaimNextAsync(
            cancellationToken);

        if (claim is null)
        {
            return AccountSecurityNotificationProcessingResult
                .NoNotification;
        }

        if (claim.Type ==
            AccountSecurityNotificationType.AlreadyRegistered)
        {
            var eligible = await db.Users
                .AsNoTracking()
                .AnyAsync(user =>
                    user.Id == claim.UserId &&
                    user.IsActive &&
                    user.EmailConfirmed &&
                    user.Email == claim.RecipientEmail,
                    cancellationToken);

            if (!eligible)
            {
                var failed = await failures.MarkFailedAsync(
                    claim.NotificationId,
                    claim.LeaseId,
                    permanentFailure: true,
                    cancellationToken: cancellationToken);

                return failed
                    ? AccountSecurityNotificationProcessingResult.InvalidMessage
                    : AccountSecurityNotificationProcessingResult.LeaseLost;
            }
        }

        if (claim.Type ==
            AccountSecurityNotificationType.WorkspaceOwnershipRequested)
        {
            var now = timeProvider.GetUtcNow().UtcDateTime;

            var eligible = await db.WorkspaceOwnershipTransfers
                .AsNoTracking()
                .AnyAsync(item =>
                    item.Id == claim.EventId &&
                    item.RecipientUserId == claim.UserId &&
                    item.CreatedAt <= now &&
                    item.ExpiresAt > now &&
                    item.AcceptedAt == null &&
                    item.DeclinedAt == null &&
                    item.CancelledAt == null &&
                    item.Workspace.LifecycleStatus ==
                        WorkspaceLifecycleStatus.Active &&
                    db.WorkspaceMemberships.Any(member =>
                        member.WorkspaceId == item.WorkspaceId &&
                        member.UserId == claim.UserId &&
                        member.User.IsActive &&
                        member.User.EmailConfirmed &&
                        member.User.Email == claim.RecipientEmail &&
                        (member.Role == WorkspaceRole.Member ||
                         member.Role == WorkspaceRole.Admin)) &&
                    db.WorkspaceMemberships.Any(member =>
                        member.WorkspaceId == item.WorkspaceId &&
                        member.UserId == item.RequestedByUserId &&
                        member.User.IsActive &&
                        member.Role == WorkspaceRole.Owner) &&
                    db.WorkspaceMemberships.Count(member =>
                        member.WorkspaceId == item.WorkspaceId &&
                        member.Role == WorkspaceRole.Owner) == 1,
                    cancellationToken);

            if (!eligible)
            {
                var failed = await failures.MarkFailedAsync(
                    claim.NotificationId,
                    claim.LeaseId,
                    permanentFailure: true,
                    cancellationToken: cancellationToken);

                return failed
                    ? AccountSecurityNotificationProcessingResult.InvalidMessage
                    : AccountSecurityNotificationProcessingResult.LeaseLost;
            }
        }

        EmailMessage message;

        try
        {
            message = messages.CreateFromClaim(claim);
        }
        catch (ArgumentException)
        {
            logger.LogWarning(
                "Invalid account security notification message.");

            var failed = await failures.MarkFailedAsync(
                claim.NotificationId,
                claim.LeaseId,
                permanentFailure: true,
                cancellationToken: cancellationToken);

            return failed
                ? AccountSecurityNotificationProcessingResult.InvalidMessage
                : AccountSecurityNotificationProcessingResult.LeaseLost;
        }

        if (!await leases.IsOwnedAsync(
                claim.NotificationId,
                claim.LeaseId,
                cancellationToken))
        {
            return AccountSecurityNotificationProcessingResult
                .LeaseLost;
        }

        try
        {
            var remaining = claim.LeaseExpiresAt -
                timeProvider.GetUtcNow().UtcDateTime;

            var deliveryBudget =
                remaining - TimeSpan.FromSeconds(30);

            if (deliveryBudget <= TimeSpan.Zero)
            {
                return await HandleDeliveryFailureAsync(
                    claim, cancellationToken);
            }

            using var deadline = new CancellationTokenSource(
                deliveryBudget, timeProvider);

            using var deliveryCancellation =
                CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken, deadline.Token);

            await sender.SendAsync(
                message,
                deliveryCancellation.Token);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (EmailDeliveryException)
        {
            return await HandleDeliveryFailureAsync(
                claim, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return await HandleDeliveryFailureAsync(
                claim, cancellationToken);
        }

        using var finalizationTimeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(15),
            timeProvider);

        var delivered = await completion.MarkDeliveredAsync(
            claim.NotificationId,
            claim.LeaseId,
            finalizationTimeout.Token);

        if (!delivered)
        {
            logger.LogWarning(
                "Notification delivery completed without valid lease ownership.");
        }

        return delivered
            ? AccountSecurityNotificationProcessingResult.Delivered
            : AccountSecurityNotificationProcessingResult.LeaseLost;
    }

    private async Task<AccountSecurityNotificationProcessingResult>
        HandleDeliveryFailureAsync(
            AccountSecurityNotificationClaim claim,
            CancellationToken cancellationToken)
    {
        logger.LogWarning(
            "Account security notification delivery failed.");

        var failed = await failures.MarkFailedAsync(
            claim.NotificationId,
            claim.LeaseId,
            cancellationToken: cancellationToken);

        return failed
            ? AccountSecurityNotificationProcessingResult.DeliveryFailed
            : AccountSecurityNotificationProcessingResult.LeaseLost;
    }
}
