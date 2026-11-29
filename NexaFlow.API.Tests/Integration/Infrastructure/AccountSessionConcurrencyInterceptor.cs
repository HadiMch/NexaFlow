using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

using Gate = NexaFlow.API.Tests.Integration.Infrastructure
    .EmailChangeConcurrencyInterceptor.SynchronizationGate;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class AccountSessionConcurrencyInterceptor
    : DbCommandInterceptor
{
    private Gate? _gate;

    public Gate Arm(int expectedArrivals)
    {
        var gate = new Gate(expectedArrivals);

        if (Interlocked.CompareExchange(
                ref _gate,
                gate,
                null) is not null)
        {
            throw new InvalidOperationException(
                "Session concurrency interceptor is already armed.");
        }

        return gate;
    }

    public void Disarm()
    {
        Interlocked.Exchange(ref _gate, null)?.Release();
    }

    public override async ValueTask<InterceptionResult<DbDataReader>>
        ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
    {
        var gate = Volatile.Read(ref _gate);

        if (gate is not null &&
            command.CommandText.Contains(
                "FROM \"AspNetUsers\"",
                StringComparison.OrdinalIgnoreCase) &&
            command.CommandText.Contains(
                "FOR UPDATE",
                StringComparison.OrdinalIgnoreCase))
        {
            await gate.ArriveAsync(cancellationToken);
        }

        return await base.ReaderExecutingAsync(
            command,
            eventData,
            result,
            cancellationToken);
    }
}
