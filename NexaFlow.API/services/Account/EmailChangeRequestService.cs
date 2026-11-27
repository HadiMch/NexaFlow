using Microsoft.AspNetCore.Identity;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

public sealed class EmailChangeRequestService(
    UserManager<ApplicationUser> userManager,
    AccountPasswordVerificationService passwordVerification,
    PendingEmailChangeFactory requestFactory,
    PendingEmailChangeStore requestStore,
    AccountVerificationDeliveryValidator deliveryValidator,
    AccountEmailMessageFactory messageFactory,
    IEmailSender emailSender,
    ILogger<EmailChangeRequestService> logger)
{
    public async Task<EmailChangeRequestResult> RequestAsync(
        ApplicationUser user,
        RequestEmailChangeDto request,
        CancellationToken cancellationToken = default)
    {
        if (!user.IsActive ||
            !EmailAddressValidator.IsValid(user.Email))
        {
            return new(
                EmailChangeRequestStatus.InactiveAccount);
        }

        var newEmail = request.NewEmail?.Trim();

        if (newEmail is null ||
            !EmailAddressValidator.IsValid(newEmail))
        {
            return new(
                EmailChangeRequestStatus.InvalidEmail);
        }

        var normalizedEmail =
            userManager.NormalizeEmail(newEmail);

        if (string.IsNullOrWhiteSpace(normalizedEmail) ||
            normalizedEmail.Length > 256)
        {
            return new(
                EmailChangeRequestStatus.InvalidEmail);
        }

        var expectedSecurityStamp = user.SecurityStamp;

        if (string.IsNullOrWhiteSpace(expectedSecurityStamp) ||
            !user.EmailConfirmed)
        {
            return new(
                EmailChangeRequestStatus.InactiveAccount);
        }

        var passwordResult =
            await passwordVerification.VerifyAsync(
                user,
                request.CurrentPassword);

        if (passwordResult.IsLockedOut)
        {
            return new(
                EmailChangeRequestStatus.AccountLocked);
        }

        if (!passwordResult.Succeeded)
        {
            return new(
                EmailChangeRequestStatus.PasswordVerificationFailed);
        }

        if (string.Equals(
            user.NormalizedEmail,
            normalizedEmail,
            StringComparison.Ordinal))
        {
            return new(
                EmailChangeRequestStatus.EmailUnchanged);
        }

        var existingUser =
            await userManager.FindByEmailAsync(newEmail);

        if (existingUser is not null)
        {
            return new(
                EmailChangeRequestStatus.EmailUnavailable);
        }

        cancellationToken.ThrowIfCancellationRequested();

        var token =
            await userManager.GenerateChangeEmailTokenAsync(
                user,
                newEmail);

        var pendingRequest = requestFactory.Create(
            user,
            newEmail,
            normalizedEmail,
            token);

        var message =
            messageFactory.CreateEmailChangeVerification(
                newEmail,
                pendingRequest.Id,
                token);

        var stored = await requestStore.ReplaceForAccountAsync(
            pendingRequest,
            expectedSecurityStamp,
            cancellationToken);

        if (!stored)
        {
            return new(
                EmailChangeRequestStatus.ConcurrentModification);
        }

        try
        {
            if (!await deliveryValidator.CanDeliverEmailChangeAsync(
                    pendingRequest,
                    expectedSecurityStamp,
                    cancellationToken))
            {
                await CancelFailedDeliveryAsync(pendingRequest);

                return new(
                    EmailChangeRequestStatus.ConcurrentModification);
            }

            await emailSender.SendAsync(
                message,
                cancellationToken);
        }
        catch (EmailDeliveryException)
        {
            await CancelFailedDeliveryAsync(pendingRequest);

            return new(
                EmailChangeRequestStatus.DeliveryFailed);
        }
        catch (OperationCanceledException)
        {
            await CancelFailedDeliveryAsync(pendingRequest);

            throw;
        }

        return new(
            EmailChangeRequestStatus.Success,
            pendingRequest.ExpiresAt);
    }

    private async Task CancelFailedDeliveryAsync(
        PendingEmailChange request)
    {
        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(10));

        try
        {
            await requestStore.CancelAsync(
                request.Id,
                request.UserId,
                timeout.Token);
        }
        catch (Exception)
        {
            logger.LogError(
                "Unable to cancel an email change request " +
                "after unsuccessful email delivery.");
        }
    }
}