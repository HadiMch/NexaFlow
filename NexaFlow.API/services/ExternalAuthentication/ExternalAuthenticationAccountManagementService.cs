using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Services.SecurityActivity;

namespace NexaFlow.API.Services.ExternalAuthentication;

public sealed class ExternalAuthenticationAccountManagementService(
    AppDbContext db,
    UserManager<ApplicationUser> users,
    AccountMfaAccountLock accountLock,
    AccountMfaSessionEligibility sessionEligibility,
    AccountSecurityEventWriter securityEvents)
{
    public async Task<IReadOnlyList<ExternalAuthenticationLinkedAccountResponse>>
        ListAsync(string userId)
    {
        var user = await users.FindByIdAsync(userId);

        if (user is null)
            return [];

        var logins = await users.GetLoginsAsync(user);

        return logins
            .Where(login =>
                ExternalAuthenticationProviders.IsSupported(
                    login.LoginProvider))
            .OrderBy(login => login.LoginProvider)
            .Select(login =>
                new ExternalAuthenticationLinkedAccountResponse(
                    login.LoginProvider,
                    login.ProviderDisplayName ??
                        login.LoginProvider))
            .ToArray();
    }

    public async Task<ExternalAuthenticationUnlinkResult> UnlinkAsync(
        string userId,
        string provider,
        Guid sessionId,
        string expectedSecurityStamp,
        CancellationToken ct)
    {
        var normalizedProvider = NormalizeProvider(provider);

        if (normalizedProvider is null)
            return ExternalAuthenticationUnlinkResult.NotFound;

        await using var transaction =
            await db.Database.BeginTransactionAsync(ct);

        var user = await accountLock.AcquireAsync(userId, ct);

        if (user is null)
            return ExternalAuthenticationUnlinkResult.AccountUnavailable;

        if (!await sessionEligibility.IsEligibleAsync(
                user,
                sessionId,
                expectedSecurityStamp,
                ct))
        {
            return ExternalAuthenticationUnlinkResult.AccountUnavailable;
        }

        var logins = await users.GetLoginsAsync(user);

        var target = logins.FirstOrDefault(login =>
            login.LoginProvider == normalizedProvider);

        if (target is null)
            return ExternalAuthenticationUnlinkResult.NotFound;

        var hasPassword = await users.HasPasswordAsync(user);

        var hasOtherExternalLogin = logins.Any(login =>
            !string.Equals(
                login.LoginProvider,
                normalizedProvider,
                StringComparison.Ordinal));

        var hasActivePasskey = await db.AccountPasskeys
            .AnyAsync(
                passkey =>
                    passkey.UserId == userId &&
                    passkey.RevokedAt == null,
                ct);

        if (!hasPassword &&
            !hasOtherExternalLogin &&
            !hasActivePasskey)
        {
            return ExternalAuthenticationUnlinkResult
                .LastAuthenticationMethod;
        }

        var removal = await users.RemoveLoginAsync(
            user,
            target.LoginProvider,
            target.ProviderKey);

        if (!removal.Succeeded)
            return ExternalAuthenticationUnlinkResult.Failed;

        securityEvents.Add(user.Id, AccountSecurityEventType.ExternalLoginUnlinked, sessionId: sessionId);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return ExternalAuthenticationUnlinkResult.Success;
    }

    private static string? NormalizeProvider(string? provider)
    {
        if (string.Equals(
            provider,
            ExternalAuthenticationProviders.Google,
            StringComparison.OrdinalIgnoreCase))
        {
            return ExternalAuthenticationProviders.Google;
        }

        if (string.Equals(
            provider,
            ExternalAuthenticationProviders.Microsoft,
            StringComparison.OrdinalIgnoreCase))
        {
            return ExternalAuthenticationProviders.Microsoft;
        }

        return null;
    }
}