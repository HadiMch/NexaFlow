using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class AccountWorkspaceLifecycleConcurrencyInterceptor
    : DbCommandInterceptor
{
    private int lockAttempts;
    private int firstLockObserved;
    private int armed;

    private readonly TaskCompletionSource firstLockAcquired =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource secondLockAttempted =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly TaskCompletionSource releaseFirst =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public int LockAttempts => Volatile.Read(ref lockAttempts);

    public void Arm()
    {
        if (Interlocked.CompareExchange(ref armed, 1, 0) != 0)
            throw new InvalidOperationException(
                "Workspace lifecycle interceptor is already armed.");
    }

    public void Disarm()
    {
        Interlocked.Exchange(ref armed, 0);
        releaseFirst.TrySetResult();
    }

    public Task WaitForFirstLockAsync(CancellationToken ct = default) =>
        firstLockAcquired.Task.WaitAsync(ct);

    public Task WaitForSecondAttemptAsync(CancellationToken ct = default) =>
        secondLockAttempted.Task.WaitAsync(ct);

    public override ValueTask<InterceptionResult<DbDataReader>>
        ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
    {
        if (Volatile.Read(ref armed) == 1 &&
            IsAccountLock(command))
        {
            if (Interlocked.Increment(ref lockAttempts) >= 2)
                secondLockAttempted.TrySetResult();
        }

        return ValueTask.FromResult(result);
    }

    public override async ValueTask<DbDataReader>
        ReaderExecutedAsync(
            DbCommand command,
            CommandExecutedEventData eventData,
            DbDataReader result,
            CancellationToken cancellationToken = default)
    {
        if (Volatile.Read(ref armed) == 1 &&
            IsAccountLock(command) &&
            Interlocked.CompareExchange(
                ref firstLockObserved, 1, 0) == 0)
        {
            firstLockAcquired.TrySetResult();

            await releaseFirst.Task.WaitAsync(cancellationToken);
        }

        return result;
    }

    private static bool IsAccountLock(DbCommand command)
    {
        return command.CommandText.Contains(
                   "FOR UPDATE",
                   StringComparison.OrdinalIgnoreCase) &&
               command.CommandText.Contains(
                   "\"AspNetUsers\"",
                   StringComparison.OrdinalIgnoreCase);
    }
}
