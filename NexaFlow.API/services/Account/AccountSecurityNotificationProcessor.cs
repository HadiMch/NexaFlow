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
    ILogger<AccountSecurityNotificationProcessor> logger)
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
