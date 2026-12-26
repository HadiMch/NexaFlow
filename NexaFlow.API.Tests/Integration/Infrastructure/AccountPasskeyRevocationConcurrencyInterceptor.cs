using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class AccountPasskeyRevocationConcurrencyInterceptor
    : DbCommandInterceptor
{
    private int observing;
    private int observingAuthenticationLock;

    private readonly TaskCompletionSource attemptObserved =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource authenticationLockAttemptObserved =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void Arm()
    {
        Interlocked.Exchange(ref observing, 1);
    }

    public Task WaitForAttemptAsync(CancellationToken ct = default) =>
        attemptObserved.Task.WaitAsync(ct);

    public void ArmAuthenticationLockAttempt() =>
        Interlocked.Exchange(ref observingAuthenticationLock, 1);

    public Task WaitForAuthenticationLockAttemptAsync(
        CancellationToken ct = default) =>
        authenticationLockAttemptObserved.Task.WaitAsync(ct);

    private void Observe(DbCommand command)
    {
        if (Volatile.Read(ref observing) == 1 &&
            command.CommandText.Contains(
                "UPDATE",
                StringComparison.OrdinalIgnoreCase) &&
            command.CommandText.Contains(
                "AccountPasskeys",
                StringComparison.OrdinalIgnoreCase))
        {
            attemptObserved.TrySetResult();
        }

        if (Volatile.Read(ref observingAuthenticationLock) == 1 &&
            command.CommandText.Contains("SELECT", StringComparison.OrdinalIgnoreCase) &&
            command.CommandText.Contains("FOR UPDATE", StringComparison.OrdinalIgnoreCase) &&
            command.CommandText.Contains("AccountPasskeys", StringComparison.OrdinalIgnoreCase))
        {
            authenticationLockAttemptObserved.TrySetResult();
        }
    }

    public override ValueTask<InterceptionResult<int>>
        NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
    {
        Observe(command);
        return ValueTask.FromResult(result);
    }

    public override ValueTask<InterceptionResult<DbDataReader>>
        ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
    {
        Observe(command);
        return ValueTask.FromResult(result);
    }
}