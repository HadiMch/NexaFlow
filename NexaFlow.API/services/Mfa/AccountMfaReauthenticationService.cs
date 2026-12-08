using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Services.SecurityActivity;

using Microsoft.AspNetCore.Identity;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaReauthenticationService(
    UserManager<ApplicationUser> users,
    AppDbContext db,
    AccountSecurityEventWriter eventWriter)
{
    public async Task<bool> VerifyPasswordAsync(
        ApplicationUser account,
        string? password)
    {
        if (!account.IsActive ||
            !account.EmailConfirmed ||
            string.IsNullOrWhiteSpace(password) ||
            password.Length > 256 ||
            !account.LockoutEnabled ||
            await users.IsLockedOutAsync(account))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(account.PasswordHash))
        {
            var verification = users.PasswordHasher.VerifyHashedPassword(
                account,
                account.PasswordHash,
                password);

            if (verification is
                PasswordVerificationResult.Success or
                PasswordVerificationResult.SuccessRehashNeeded)
            {
                return true;
            }
        }

        await RecordFailureAsync(account);

        return false;
    }

    public async Task RecordFailureAsync(
        ApplicationUser account)
    {
        if (!account.LockoutEnabled ||
            await users.IsLockedOutAsync(account))
        {
            return;
        }

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "MFA failure accounting requires a transaction.");
        }

        var result = await users.AccessFailedAsync(account);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                "Unable to record MFA verification failure.");
        }

        if (await users.IsLockedOutAsync(account))
        {
            await db.Entry(account).ReloadAsync();

            if (account.LockoutEnd is { } lockoutEnd)
            {
                var recorded = await db.AccountSecurityEvents
                    .AnyAsync(item =>
                        item.UserId == account.Id &&
                        item.Type == AccountSecurityEventType.AccountLocked &&
                        item.LockoutEnd == lockoutEnd);

                if (!recorded)
                {
                    eventWriter.Add(
                        account.Id,
                        AccountSecurityEventType.AccountLocked,
                        lockoutEnd: lockoutEnd);
                }
            }
        }
    }
}
