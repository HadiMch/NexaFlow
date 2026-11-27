using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

public sealed class PasswordResetRequestProcessor(
    PasswordResetEligibilityService eligibility,
    AccountVerificationDeliveryValidator deliveryValidator,
    PasswordResetTokenService tokens,
    PendingPasswordResetFactory requestFactory,
    PendingPasswordResetStore store,
    PasswordResetCancellationService cancellation,
    PasswordResetEmailMessageFactory messages,
    IEmailSender sender,
    IOptions<AccountSecurityOptions> securityOptions,
    TimeProvider timeProvider,
    ILogger<PasswordResetRequestProcessor> logger)
    : IPasswordResetRequestProcessor
{
    public static readonly TimeSpan MaximumQueueAge =
        TimeSpan.FromMinutes(2);

    public async Task<PasswordResetProcessingResult> ProcessAsync(
        PasswordResetQueueItem item,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(item);

        cancellationToken.ThrowIfCancellationRequested();

        var now = timeProvider.GetUtcNow();

        if (item.SubmittedAt > now ||
            now - item.SubmittedAt >= MaximumQueueAge)
        {
            return PasswordResetProcessingResult.ExpiredSubmission;
        }

        var user = await eligibility.FindEligibleAccountAsync(
            item.Email,
            cancellationToken);

        if (user is null)
        {
            return PasswordResetProcessingResult.IneligibleAccount;
        }

        var expectedSecurityStamp = user.SecurityStamp;

        if (string.IsNullOrWhiteSpace(expectedSecurityStamp))
        {
            return PasswordResetProcessingResult.IneligibleAccount;
        }

        var token = await tokens.GenerateAsync(user);

        cancellationToken.ThrowIfCancellationRequested();

        var request = requestFactory.Create(user, token);

        var message = messages.Create(
            request.OriginalEmail,
            request.Id,
            token);

        var cooldown = TimeSpan.FromMinutes(
            securityOptions.Value.PasswordResetCooldownMinutes);

        if (!await store.TryCreateForAccountAsync(
                request,
                expectedSecurityStamp,
                cooldown,
                cancellationToken))
        {
            return PasswordResetProcessingResult.Throttled;
        }

        try
        {
            if (!await deliveryValidator.CanDeliverPasswordResetAsync(
                    request,
                    expectedSecurityStamp,
                    cancellationToken))
            {
                await CancelFailedRequestAsync(
                    request.Id,
                    request.UserId);

                return PasswordResetProcessingResult.AccountChanged;
            }

            await sender.SendAsync(
                message,
                cancellationToken);

            return PasswordResetProcessingResult.EmailSent;
        }
        catch (EmailDeliveryException)
        {
            await CancelFailedRequestAsync(
                request.Id,
                request.UserId);

            return PasswordResetProcessingResult.DeliveryFailed;
        }
        catch (OperationCanceledException)
        {
            await CancelFailedRequestAsync(
                request.Id,
                request.UserId);

            if (cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            return PasswordResetProcessingResult.DeliveryFailed;
        }
    }

    private async Task CancelFailedRequestAsync(
        Guid requestId,
        string userId)
    {
        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(10),
            timeProvider);

        try
        {
            await cancellation.CancelAsync(
                requestId,
                userId,
                timeout.Token);
        }
        catch (Exception exception)
        {
            logger.LogWarning(
                "Recovery request cleanup failed. Exception type: {Type}",
                exception.GetType().Name);

            throw;
        }
    }
}
