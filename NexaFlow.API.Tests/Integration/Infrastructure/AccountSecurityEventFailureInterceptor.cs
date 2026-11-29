using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class AccountSecurityEventFailureInterceptor
    : SaveChangesInterceptor
{
    private int _failNextWrite;

    public void FailNextWrite()
    {
        Interlocked.Exchange(ref _failNextWrite, 1);
    }

    public void Reset()
    {
        Interlocked.Exchange(ref _failNextWrite, 0);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        var containsSecurityEvent =
            eventData.Context?.ChangeTracker
                .Entries<AccountSecurityEvent>()
                .Any(entry =>
                    entry.State == EntityState.Added) == true;

        if (containsSecurityEvent &&
            Interlocked.Exchange(ref _failNextWrite, 0) == 1)
        {
            throw new InvalidOperationException(
                "Injected account security event persistence failure.");
        }

        return base.SavingChangesAsync(
            eventData,
            result,
            cancellationToken);
    }
}
