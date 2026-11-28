
using System.Collections.Concurrent;
using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class QueryCountingInterceptor : DbCommandInterceptor
{
    private long _count;

    private readonly ConcurrentQueue<string> _commands = new();

    public long Count => Interlocked.Read(ref _count);

    public IReadOnlyList<string> CommandCategories =>
        _commands.ToArray();

    public void Reset()
    {
        Interlocked.Exchange(ref _count, 0);
        _commands.Clear();
    }

    private void Record(DbCommand command)
    {
        Interlocked.Increment(ref _count);

        // Record only table categories, never SQL parameters.
        var sql = command.CommandText;

        var category =
            sql.Contains("\"AspNetUserClaims\"", StringComparison.Ordinal)
                ? "Identity user claims"
                : sql.Contains("\"AspNetUserRoles\"", StringComparison.Ordinal)
                    ? "Identity user roles"
                    : sql.Contains("\"AspNetUsers\"", StringComparison.Ordinal)
                        ? "Identity user"
                        : sql.Contains("\"WorkspaceMemberships\"", StringComparison.Ordinal)
                            ? "Workspace memberships"
                            : sql.Contains("\"AccountSessions\"", StringComparison.Ordinal)
                                ? "Account sessions"
                            : "Other query";

        _commands.Enqueue(category);
    }

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result)
    {
        Record(command);

        return base.ReaderExecuting(command, eventData, result);
    }

    public override ValueTask<InterceptionResult<DbDataReader>>
        ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
    {
        Record(command);

        return base.ReaderExecutingAsync(
            command,
            eventData,
            result,
            cancellationToken);
    }
}
