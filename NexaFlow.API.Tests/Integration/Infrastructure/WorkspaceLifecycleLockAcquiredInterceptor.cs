using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class WorkspaceLifecycleLockAcquiredInterceptor
    : DbCommandInterceptor
{
    private readonly TaskCompletionSource acquired =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource released =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task WaitUntilAcquiredAsync(CancellationToken ct)
        => acquired.Task.WaitAsync(ct);

    public void Release()
        => released.TrySetResult();

    public override async ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        if (command.CommandText.Contains(
                "FOR UPDATE",
                StringComparison.OrdinalIgnoreCase) &&
            command.CommandText.Contains(
                "\"Workspaces\"",
                StringComparison.OrdinalIgnoreCase))
        {
            acquired.TrySetResult();
            await released.Task.WaitAsync(cancellationToken);
        }

        return result;
    }
}
