using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationRequestReplacementService(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<bool> CancelAsync(
        PendingAccountRegistration registration,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(registration);

        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Registration replacement requires an active transaction.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var stamp = Guid.NewGuid();

        var updated = await db.PendingAccountRegistrations
            .Where(item =>
                item.Id == registration.Id &&
                item.UserId == registration.UserId &&
                item.ConcurrencyStamp == registration.ConcurrencyStamp &&
                item.Email == registration.Email &&
                item.NormalizedEmail == registration.NormalizedEmail &&
                item.SecurityStamp == registration.SecurityStamp &&
                item.TokenHash == registration.TokenHash &&
                item.ConsumedAt == null &&
                item.CancelledAt == null &&
                item.CreatedAt <= now &&
                item.User.IsActive &&
                !item.User.EmailConfirmed &&
                !item.User.TwoFactorEnabled &&
                item.User.Email == item.Email &&
                item.User.NormalizedEmail == item.NormalizedEmail &&
                item.User.SecurityStamp == item.SecurityStamp &&
                item.User.PasswordHash != null &&
                item.User.PasswordHash != "")
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        item => item.CancelledAt,
                        (DateTime?)now)
                    .SetProperty(
                        item => item.ConcurrencyStamp,
                        stamp),
                ct);

        return updated == 1;
    }
}
