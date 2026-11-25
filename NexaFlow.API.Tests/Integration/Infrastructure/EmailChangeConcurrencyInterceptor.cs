using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class EmailChangeConcurrencyInterceptor
    : DbCommandInterceptor
{
    private SynchronizationGate? _gate;

    public SynchronizationGate Arm(
        int expectedArrivals)
    {
        var gate = new SynchronizationGate(
            expectedArrivals);

        if (Interlocked.CompareExchange(
                ref _gate,
                gate,
                null) is not null)
        {
            throw new InvalidOperationException(
                "The concurrency interceptor is already armed.");
        }

        return gate;
    }

    public void Disarm()
    {
        var gate = Interlocked.Exchange(
            ref _gate,
            null);

        gate?.Release();
    }

    public override async ValueTask<
        InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
    {
        var gate = Volatile.Read(ref _gate);

        if (gate is not null &&
            IsEmailChangeConsumption(command))
        {
            await gate.ArriveAsync(
                cancellationToken);
        }

        return await base.NonQueryExecutingAsync(
            command,
            eventData,
            result,
            cancellationToken);
    }

    private static bool IsEmailChangeConsumption(
        DbCommand command)
    {
        var sql = command.CommandText;

        return sql.TrimStart().StartsWith(
                "UPDATE \"PendingEmailChanges\"",
                StringComparison.OrdinalIgnoreCase) &&
            sql.Contains(
                "SET \"ConsumedAt\"",
                StringComparison.OrdinalIgnoreCase);
    }

    public sealed class SynchronizationGate
    {
        private readonly int _expectedArrivals;

        private int _arrivals;

        private readonly TaskCompletionSource _ready =
            new(TaskCreationOptions
                .RunContinuationsAsynchronously);

        private readonly TaskCompletionSource _released =
            new(TaskCreationOptions
                .RunContinuationsAsynchronously);

        internal SynchronizationGate(
            int expectedArrivals)
        {
            if (expectedArrivals < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(expectedArrivals));
            }

            _expectedArrivals = expectedArrivals;
        }

        public int Arrivals =>
            Volatile.Read(ref _arrivals);

        internal async Task ArriveAsync(
            CancellationToken cancellationToken)
        {
            var arrivals = Interlocked.Increment(
                ref _arrivals);

            if (arrivals >= _expectedArrivals)
            {
                _ready.TrySetResult();
            }

            await _released.Task.WaitAsync(
                cancellationToken);
        }

        public Task WaitUntilReadyAsync(
            CancellationToken cancellationToken)
        {
            return _ready.Task.WaitAsync(
                cancellationToken);
        }

        public void Release()
        {
            _released.TrySetResult();
        }
    }
}