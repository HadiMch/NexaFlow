using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

using Gate = NexaFlow.API.Tests.Integration.Infrastructure
    .EmailChangeConcurrencyInterceptor.SynchronizationGate;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class VerificationIssuanceConcurrencyInterceptor
    : DbCommandInterceptor
{
    private Gate? _gate;

    public Gate Arm()
    {
        var gate = new Gate(1);

        if (Interlocked.CompareExchange(
                ref _gate, gate, null) is not null)
        {
            throw new InvalidOperationException(
                "The issuance interceptor is already armed.");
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
        await SynchronizeAsync(command, cancellationToken);

        return await base.ReaderExecutingAsync(
            command, eventData, result, cancellationToken);
    }

    public override async ValueTask<InterceptionResult<int>>
        NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
    {
        await SynchronizeAsync(command, cancellationToken);

        return await base.NonQueryExecutingAsync(
            command, eventData, result, cancellationToken);
    }

    private async Task SynchronizeAsync(
        DbCommand command,
        CancellationToken cancellationToken)
    {
        var gate = Volatile.Read(ref _gate);

        if (gate is null)
        {
            return;
        }

        var sql = command.CommandText.TrimStart();

        if (sql.StartsWith(
                "INSERT INTO \"PendingEmailChanges\"",
                StringComparison.OrdinalIgnoreCase) ||
            sql.StartsWith(
                "INSERT INTO \"PendingPasswordResets\"",
                StringComparison.OrdinalIgnoreCase))
        {
            await gate.ArriveAsync(cancellationToken);
        }
    }
}
