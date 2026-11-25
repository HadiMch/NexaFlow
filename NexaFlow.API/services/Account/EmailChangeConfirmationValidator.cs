using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class EmailChangeConfirmationValidator(
    UserManager<ApplicationUser> userManager,
    AccountVerificationTokenService tokenService,
    TimeProvider timeProvider)
{
    public async Task<bool> ValidateAsync(
        ApplicationUser user,
        PendingEmailChange request,
        string? encodedToken)
    {
        if (!user.IsActive ||
            string.IsNullOrWhiteSpace(user.Id))
        {
            return false;
        }

        if (!string.Equals(
            request.UserId,
            user.Id,
            StringComparison.Ordinal))
        {
            return false;
        }

        if (request.CancelledAt is not null ||
            request.ConsumedAt is not null)
        {
            return false;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (request.ExpiresAt <= now ||
            request.CreatedAt > now)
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

        if (!string.Equals(
            userManager.NormalizeEmail(request.NewEmail),
            request.NormalizedNewEmail,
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
            userManager.Options.Tokens.ChangeEmailTokenProvider,
            $"ChangeEmail:{request.NewEmail}",
            token);
    }
}