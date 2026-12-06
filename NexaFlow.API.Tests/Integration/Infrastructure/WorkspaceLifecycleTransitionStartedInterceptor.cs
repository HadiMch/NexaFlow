using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class WorkspaceLifecycleTransitionStartedInterceptor
    : DbCommandInterceptor
{
    private readonly TaskCompletionSource started =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task WaitUntilStartedAsync(CancellationToken ct)
        => started.Task.WaitAsync(ct);

    public override ValueTask<InterceptionResult<int>>
        NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
    {
        if (command.CommandText.Contains(
                "\"Workspaces\"",
                StringComparison.OrdinalIgnoreCase))
        {
            started.TrySetResult();
        }

        return ValueTask.FromResult(result);
    }
}
