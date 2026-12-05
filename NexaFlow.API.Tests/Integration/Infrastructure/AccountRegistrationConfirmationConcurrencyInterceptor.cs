using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class AccountRegistrationConfirmationConcurrencyInterceptor
    : DbCommandInterceptor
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
        NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
    {
        if (command.CommandText.Contains(
            "UPDATE \"PendingAccountRegistrations\"",
            StringComparison.OrdinalIgnoreCase))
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
