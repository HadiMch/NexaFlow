using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Mfa;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaStatusService(
    AppDbContext db,
    IOptions<AccountMfaOptions> options,
    TimeProvider timeProvider)
{
    public async Task<AccountMfaStatusResponse?> GetAsync(
        string userId,
        Guid sessionId,
        CancellationToken ct)
    {
        var account = await db.Users
            .AsNoTracking()
            .Where(item =>
                item.Id == userId &&
                item.IsActive &&
                item.EmailConfirmed)
            .Select(item => new
            {
                item.TwoFactorEnabled,
                item.SecurityStamp
            })
            .SingleOrDefaultAsync(ct);

        if (account is null)
            return null;

        var authenticator =
            await db.AccountMfaAuthenticators
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    item => item.UserId == userId,
                    ct);

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var enrollmentPending =
            options.Value.Enabled &&
            !account.TwoFactorEnabled &&
            authenticator is not null &&
            authenticator.EnabledAt is null &&
            authenticator.EnrollmentSessionId == sessionId &&
            authenticator.CreatedAt <= now &&
            authenticator.EnrollmentExpiresAt > now &&
            !string.IsNullOrWhiteSpace(account.SecurityStamp) &&
            string.Equals(
                authenticator.EnrollmentSecurityStamp,
                account.SecurityStamp,
                StringComparison.Ordinal);

        var remainingCodes = account.TwoFactorEnabled
            ? await db.AccountMfaRecoveryCodes.CountAsync(
                item =>
                    item.UserId == userId &&
                    item.ConsumedAt == null,
                ct)
            : 0;

        return new AccountMfaStatusResponse
        {
            Available = options.Value.Enabled,
            Enabled = account.TwoFactorEnabled,
            EnrollmentPending = enrollmentPending,
            EnabledAt = account.TwoFactorEnabled
                ? authenticator?.EnabledAt
                : null,
            RemainingRecoveryCodes = remainingCodes
        };
    }
}
