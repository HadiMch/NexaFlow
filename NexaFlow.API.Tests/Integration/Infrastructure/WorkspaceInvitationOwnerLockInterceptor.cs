using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class WorkspaceInvitationOwnerLockInterceptor(
    Func<CancellationToken, Task> callback)
    : DbCommandInterceptor
{
    private int invoked;

    public int Invocations => Volatile.Read(ref invoked);

    public override async ValueTask<InterceptionResult<DbDataReader>>
        ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
    {
        if (command.CommandText.Contains(
                "FROM \"AspNetUsers\"",
                StringComparison.OrdinalIgnoreCase) &&
            command.CommandText.Contains(
                "FOR UPDATE",
                StringComparison.OrdinalIgnoreCase) &&
            Interlocked.CompareExchange(ref invoked, 1, 0) == 0)
        {
            await callback(cancellationToken);
        }

        return result;
    }
}
