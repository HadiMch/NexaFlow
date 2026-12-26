using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Mfa;

internal sealed class AccountMfaAuthenticatorVerifier(
    AppDbContext db,
    AccountMfaKeyProtector protector,
    AccountMfaTotpService totp)
{
    public async Task<bool> TryVerifyAsync(
        string userId,
        string? code,
        CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Authenticator verification requires a transaction.");
        }

        var authenticator =
            await db.AccountMfaAuthenticators
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    item =>
                        item.UserId == userId &&
                        item.EnabledAt != null,
                    ct);

        if (authenticator is null ||
            authenticator.LastAcceptedTimeStep is null ||
            !protector.TryUnprotect(
                userId,
                authenticator.ProtectedKey,
                out var key))
        {
            return false;
        }

        if (!totp.TryVerify(
            key,
            code,
            authenticator.LastAcceptedTimeStep,
            out var acceptedStep))
        {
            return false;
        }

        var affected = await db.AccountMfaAuthenticators
            .Where(item =>
                item.UserId == userId &&
                item.EnabledAt == authenticator.EnabledAt &&
                item.ProtectedKey == authenticator.ProtectedKey &&
                item.LastAcceptedTimeStep ==
                    authenticator.LastAcceptedTimeStep &&
                item.LastAcceptedTimeStep < acceptedStep)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    item => item.LastAcceptedTimeStep,
                    (long?)acceptedStep),
                ct);

        return affected == 1;
    }
}
