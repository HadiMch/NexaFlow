using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class WorkspaceOwnershipTransferSecurityConcurrencyInterceptor(
    string tableName)
    : DbCommandInterceptor
{
    private int arrivals;

    private readonly TaskCompletionSource ready =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource released =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task WaitUntilReadyAsync(CancellationToken ct)
    {
        return ready.Task.WaitAsync(ct);
    }

    public void Release()
    {
        released.TrySetResult();
    }

    public override async ValueTask<InterceptionResult<DbDataReader>>
        ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
    {
        if (!command.CommandText.Contains(
                $"FROM \"{tableName}\"",
                StringComparison.OrdinalIgnoreCase) ||
            !command.CommandText.Contains(
                "FOR UPDATE",
                StringComparison.OrdinalIgnoreCase))
        {
            return result;
        }

        if (Interlocked.Increment(ref arrivals) == 1)
        {
            ready.TrySetResult();

            await released.Task.WaitAsync(cancellationToken);
        }

        return result;
    }
}
