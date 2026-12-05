using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountRegistrationRequestConsumer(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public async Task<bool> ConsumeAsync(
        PendingAccountRegistration registration,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(registration);

        ct.ThrowIfCancellationRequested();

        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Registration consumption requires an active transaction.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var updated = await db.PendingAccountRegistrations
            .Where(item =>
                item.Id == registration.Id &&
                item.UserId == registration.UserId &&
                item.ConcurrencyStamp == registration.ConcurrencyStamp &&
                item.TokenHash == registration.TokenHash &&
                item.Email == registration.Email &&
                item.NormalizedEmail == registration.NormalizedEmail &&
                item.SecurityStamp == registration.SecurityStamp &&
                item.WorkspaceName == registration.WorkspaceName &&
                item.ConsumedAt == null &&
                item.CancelledAt == null &&
                item.CreatedAt <= now &&
                item.ExpiresAt > now &&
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
                        item => item.ConsumedAt,
                        (DateTime?)now)
                    .SetProperty(
                        item => item.ConcurrencyStamp,
                        Guid.NewGuid()),
                ct);

        return updated == 1;
    }
}
