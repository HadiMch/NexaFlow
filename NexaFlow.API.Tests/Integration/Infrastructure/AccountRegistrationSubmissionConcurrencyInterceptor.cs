using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class AccountRegistrationSubmissionConcurrencyInterceptor
    : SaveChangesInterceptor
{
    private int arrivals;

    private readonly TaskCompletionSource ready =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource released =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public int Arrivals => Volatile.Read(ref arrivals);

    public Task WaitUntilReadyAsync(CancellationToken ct = default)
    {
        return ready.Task.WaitAsync(ct);
    }

    public void Release()
    {
        released.TrySetResult();
    }

    public override async ValueTask<InterceptionResult<int>>
        SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null &&
            eventData.Context.ChangeTracker
                .Entries<ApplicationUser>()
                .Any(entry => entry.State == EntityState.Added))
        {
            if (Interlocked.Increment(ref arrivals) >= 2)
            {
                ready.TrySetResult();
            }

            await released.Task.WaitAsync(cancellationToken);
        }

        return result;
    }
}
