using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

public sealed class PasswordResetConfirmationValidator(
    UserManager<ApplicationUser> userManager,
    AccountVerificationTokenService tokenService,
    TimeProvider timeProvider)
{
    public async Task<bool> ValidateAsync(
        ApplicationUser user,
        PendingPasswordReset request,
        string? encodedToken)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(request);

        if (!user.IsActive ||
            !user.EmailConfirmed ||
            string.IsNullOrWhiteSpace(user.Id) ||
            string.IsNullOrWhiteSpace(user.SecurityStamp) ||
            string.IsNullOrWhiteSpace(user.PasswordHash) ||
            !EmailAddressValidator.IsValid(user.Email))
        {
            return false;
        }

        if (request.Id == Guid.Empty ||
            request.ConcurrencyStamp == Guid.Empty ||
            !string.Equals(
                user.Id,
                request.UserId,
                StringComparison.Ordinal))
        {
            return false;
        }

        if (request.ConsumedAt is not null ||
            request.CancelledAt is not null)
        {
            return false;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (request.CreatedAt > now ||
            request.ExpiresAt <= now ||
            request.ExpiresAt <= request.CreatedAt)
        {
            return false;
        }

        if (!string.Equals(
                user.Email,
                request.OriginalEmail,
                StringComparison.Ordinal))
        {
            return false;
        }

        if (!tokenService.TryDecodeToken(
                encodedToken,
                out var token))
        {
            return false;
        }

        if (!tokenService.MatchesHash(
                token,
                request.TokenHash))
        {
            return false;
        }

        return await userManager.VerifyUserTokenAsync(
            user,
            userManager.Options.Tokens.PasswordResetTokenProvider,
            "ResetPassword",
            token);
    }
}
