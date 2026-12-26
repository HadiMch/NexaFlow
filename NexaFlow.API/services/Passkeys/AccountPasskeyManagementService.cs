using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Passkeys;
using NexaFlow.API.Models;
using NexaFlow.API.Services.SecurityActivity;
using NexaFlow.API.Services.Mfa;

namespace NexaFlow.API.Services.Passkeys;

public sealed class AccountPasskeyManagementService(
    AppDbContext db,
    TimeProvider timeProvider,
    AccountSecurityEventWriter eventWriter,
    AccountMfaAccountLock accountLock)
{
    // Preserve compatibility with existing direct test construction.
    public AccountPasskeyManagementService(
        AppDbContext db,
        TimeProvider timeProvider,
        AccountSecurityEventWriter eventWriter)
        : this(
            db,
            timeProvider,
            eventWriter,
            new AccountMfaAccountLock(db))
    {
    }

    public AccountPasskeyManagementService(
        AppDbContext db,
        TimeProvider timeProvider)
        : this(
            db,
            timeProvider,
            new AccountSecurityEventWriter(db, timeProvider),
            new AccountMfaAccountLock(db))
    {
    }

    public async Task<IReadOnlyList<AccountPasskeySummaryResponse>>
        ListAsync(string userId, CancellationToken ct)
    {
        return await db.Set<AccountPasskey>()
            .AsNoTracking()
            .Where(x => x.UserId == userId && x.RevokedAt == null)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new AccountPasskeySummaryResponse(
                x.Id,
                x.Name,
                x.CreatedAt,
                x.LastUsedAt))
            .ToListAsync(ct);
    }

    public async Task<bool> RenameAsync(
        string userId,
        Guid passkeyId,
        string name,
        CancellationToken ct)
    {
        var normalizedName = name?.Trim();

        if (string.IsNullOrWhiteSpace(userId) ||
            passkeyId == Guid.Empty ||
            string.IsNullOrWhiteSpace(normalizedName) ||
            normalizedName.Length > 100)
        {
            return false;
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(ct);

        var affected = await db.Set<AccountPasskey>()
            .Where(x =>
                x.Id == passkeyId &&
                x.UserId == userId &&
                x.RevokedAt == null)
            .ExecuteUpdateAsync(
                update => update.SetProperty(
                    x => x.Name,
                    normalizedName),
                ct);

        if (affected != 1)
            return false;

        eventWriter.Add(
            userId,
            AccountSecurityEventType.PasskeyRenamed);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return true;
    }

    public async Task<bool> RevokeAsync(
        string userId,
        Guid passkeyId,
        CancellationToken ct)
    {
        return await RevokeWithResultAsync(userId, passkeyId, ct)
            == AccountPasskeyRevokeResult.Success;
    }

    public async Task<AccountPasskeyRevokeResult> RevokeWithResultAsync(
        string userId,
        Guid passkeyId,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(userId) ||
            passkeyId == Guid.Empty)
        {
            return AccountPasskeyRevokeResult.NotFound;
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(ct);

        var credentialId = await db.Set<AccountPasskey>()
            .AsNoTracking()
            .Where(x =>
                x.Id == passkeyId &&
                x.UserId == userId &&
                x.RevokedAt == null)
            .Select(x => x.CredentialId)
            .SingleOrDefaultAsync(ct);

        if (credentialId is null || credentialId.Length == 0)
            return AccountPasskeyRevokeResult.NotFound;

        // Preserve authentication's credential-before-account lock order.
        var credential = await AccountPasskeyCredentialLock.LockActiveAsync(
            db,
            credentialId,
            ct);

        if (credential is null ||
            credential.Id != passkeyId ||
            credential.UserId != userId)
        {
            return AccountPasskeyRevokeResult.NotFound;
        }

        var account = await accountLock.AcquireAsync(userId, ct);

        if (account is null)
            return AccountPasskeyRevokeResult.AccountUnavailable;

        var hasPassword = !string.IsNullOrEmpty(account.PasswordHash);

        var hasExternalLogin = await db.UserLogins
            .AnyAsync(login => login.UserId == userId, ct);

        var hasOtherPasskey = await db.Set<AccountPasskey>()
            .AnyAsync(x =>
                x.UserId == userId &&
                x.Id != passkeyId &&
                x.RevokedAt == null,
                ct);

        if (!hasPassword &&
            !hasExternalLogin &&
            !hasOtherPasskey)
        {
            return AccountPasskeyRevokeResult.LastAuthenticationMethod;
        }

        var now = timeProvider.GetUtcNow();

        var affected = await db.Set<AccountPasskey>()
            .Where(x =>
                x.Id == passkeyId &&
                x.UserId == userId &&
                x.RevokedAt == null)
            .ExecuteUpdateAsync(
                update => update.SetProperty(
                    x => x.RevokedAt,
                    now),
                ct);

        if (affected != 1)
            return AccountPasskeyRevokeResult.NotFound;

        eventWriter.Add(
            userId,
            AccountSecurityEventType.PasskeyRevoked);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return AccountPasskeyRevokeResult.Success;
    }
}