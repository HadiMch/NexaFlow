using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.Account;

public sealed class AccountVerificationDeliveryValidator(
    AppDbContext db,
    TimeProvider timeProvider)
{
    public Task<bool> CanDeliverEmailChangeAsync(
        PendingEmailChange request,
        string expectedSecurityStamp,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(expectedSecurityStamp))
        {
            return Task.FromResult(false);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        return db.PendingEmailChanges
            .AsNoTracking()
            .TagWith("EmailChangeVerificationDelivery")
            .AnyAsync(item =>
                item.Id == request.Id &&
                item.UserId == request.UserId &&
                item.OriginalEmail == request.OriginalEmail &&
                item.NewEmail == request.NewEmail &&
                item.TokenHash == request.TokenHash &&
                item.ConcurrencyStamp == request.ConcurrencyStamp &&
                item.ConsumedAt == null &&
                item.CancelledAt == null &&
                item.ExpiresAt > now &&
                item.User.IsActive &&
                item.User.EmailConfirmed &&
                item.User.Email == request.OriginalEmail &&
                item.User.SecurityStamp == expectedSecurityStamp &&
                item.User.PasswordHash != null &&
                item.User.PasswordHash != "",
                cancellationToken);
    }

    public Task<bool> CanDeliverPasswordResetAsync(
        PendingPasswordReset request,
        string expectedSecurityStamp,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(expectedSecurityStamp))
        {
            return Task.FromResult(false);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        return db.PendingPasswordResets
            .AsNoTracking()
            .TagWith("PasswordResetVerificationDelivery")
            .AnyAsync(item =>
                item.Id == request.Id &&
                item.UserId == request.UserId &&
                item.OriginalEmail == request.OriginalEmail &&
                item.TokenHash == request.TokenHash &&
                item.ConcurrencyStamp == request.ConcurrencyStamp &&
                item.ConsumedAt == null &&
                item.CancelledAt == null &&
                item.ExpiresAt > now &&
                item.User.IsActive &&
                item.User.EmailConfirmed &&
                item.User.Email == request.OriginalEmail &&
                item.User.SecurityStamp == expectedSecurityStamp &&
                item.User.PasswordHash != null &&
                item.User.PasswordHash != "",
                cancellationToken);
    }
}
