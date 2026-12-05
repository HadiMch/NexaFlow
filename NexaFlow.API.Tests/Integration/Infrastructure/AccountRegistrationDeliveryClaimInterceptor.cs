using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class AccountRegistrationDeliveryClaimInterceptor
    : DbCommandInterceptor
{
    private readonly int expectedArrivals;

    private int arrivals;

    private readonly TaskCompletionSource ready =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource released =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public AccountRegistrationDeliveryClaimInterceptor(
        int expectedArrivals = 2)
    {
        if (expectedArrivals < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(expectedArrivals));
        }

        this.expectedArrivals = expectedArrivals;
    }

    public int Arrivals => Volatile.Read(ref arrivals);

    public Task WaitUntilReadyAsync(CancellationToken ct)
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
        if (!command.CommandText.Contains(
                "UPDATE \"AccountRegistrationDeliveries\"",
                StringComparison.OrdinalIgnoreCase))
        {
            return result;
        }

        if (Interlocked.Increment(ref arrivals) == expectedArrivals)
        {
            ready.TrySetResult();
        }

        await released.Task.WaitAsync(cancellationToken);

        return result;
    }
}
