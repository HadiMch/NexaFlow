using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class AccountSecurityNotificationFailureInterceptor
    : SaveChangesInterceptor
{
    private string? _armedUserId;

    public void Arm(string userId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        if (Interlocked.CompareExchange(
                ref _armedUserId, userId, null) is not null)
        {
            throw new InvalidOperationException(
                "The notification failure interceptor is already armed.");
        }
    }

    public void Disarm()
    {
        Interlocked.Exchange(ref _armedUserId, null);
    }

    public override ValueTask<InterceptionResult<int>>
        SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
    {
        var userId = Volatile.Read(ref _armedUserId);

        if (userId is not null && eventData.Context is not null)
        {
            var notification = eventData.Context.ChangeTracker
                .Entries<AccountSecurityNotification>()
                .FirstOrDefault(entry =>
                    entry.State == EntityState.Added &&
                    entry.Entity.UserId == userId);

            if (notification is not null &&
                Interlocked.CompareExchange(
                    ref _armedUserId, null, userId) == userId)
            {
                notification.Entity.AttemptCount = -1;
            }
        }

        return base.SavingChangesAsync(
            eventData,
            result,
            cancellationToken);
    }
}
