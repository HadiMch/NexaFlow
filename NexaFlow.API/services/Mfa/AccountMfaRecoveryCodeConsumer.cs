using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.Mfa;

internal sealed class AccountMfaRecoveryCodeConsumer(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<bool> TryConsumeAsync(
        string userId,
        string? code,
        CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Recovery-code redemption requires a transaction.");
        }

        if (!AccountMfaRecoveryCodeService.TryNormalize(
            code, out var normalized))
        {
            return false;
        }

        var hash = AccountMfaRecoveryCodeService.Hash(normalized);

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var affected = await db.AccountMfaRecoveryCodes
            .Where(item =>
                item.UserId == userId &&
                item.CodeHash == hash &&
                item.ConsumedAt == null &&
                item.CreatedAt <= now)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    item => item.ConsumedAt,
                    (DateTime?)now),
                ct);

        return affected == 1;
    }
}
