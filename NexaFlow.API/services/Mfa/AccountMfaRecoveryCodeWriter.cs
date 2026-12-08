using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Mfa;

public sealed class AccountMfaRecoveryCodeWriter(
    AppDbContext db,
    AccountMfaRecoveryCodeService codes,
    TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<string>> ReplaceAsync(
        string userId,
        CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Recovery-code replacement requires a transaction.");
        }

        await db.AccountMfaRecoveryCodes
            .Where(item => item.UserId == userId)
            .ExecuteDeleteAsync(ct);

        var generated = codes.GenerateCodes();

        var now = timeProvider.GetUtcNow().UtcDateTime;

        foreach (var code in generated)
        {
            db.AccountMfaRecoveryCodes.Add(
                new AccountMfaRecoveryCode
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    CodeHash =
                        AccountMfaRecoveryCodeService.Hash(code),
                    CreatedAt = now
                });
        }

        await db.SaveChangesAsync(ct);

        return generated;
    }
}
