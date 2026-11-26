using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class AccountSecurityNotificationConcurrencyInterceptor
    : DbCommandInterceptor
{
    private EmailChangeConcurrencyInterceptor.SynchronizationGate? _gate;

    public EmailChangeConcurrencyInterceptor.SynchronizationGate Arm(
        int expectedArrivals)
    {
        var gate =
            new EmailChangeConcurrencyInterceptor.SynchronizationGate(
                expectedArrivals);

        if (Interlocked.CompareExchange(
                ref _gate, gate, null) is not null)
        {
            throw new InvalidOperationException(
                "The notification concurrency interceptor is already armed.");
        }

        return gate;
    }

    public void Disarm()
    {
        Interlocked.Exchange(ref _gate, null)?.Release();
    }

    public override async ValueTask<InterceptionResult<int>>
        NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
    {
        var gate = Volatile.Read(ref _gate);

        if (gate is not null &&
            (IsNotificationLeaseUpdate(command) ||
             IsNotificationReconciliationUpdate(command) ||
             IsNotificationRetentionDelete(command)))
        {
            await gate.ArriveAsync(cancellationToken);
        }

        return await base.NonQueryExecutingAsync(
            command,
            eventData,
            result,
            cancellationToken);
    }

    private static bool IsNotificationRetentionDelete(
        DbCommand command)
    {
        return command.CommandText.TrimStart().StartsWith(
            "DELETE FROM \"AccountSecurityNotifications\"",
            StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsNotificationReconciliationUpdate(
        DbCommand command)
    {
        var sql = command.CommandText.TrimStart();

        return sql.StartsWith(
                   "UPDATE \"AccountSecurityNotifications\"",
                   StringComparison.OrdinalIgnoreCase) &&
               sql.Contains("\"Status\"") &&
               sql.Contains("\"FailedAt\"") &&
               sql.Contains("\"ConcurrencyStamp\"");
    }

    private static bool IsNotificationLeaseUpdate(DbCommand command)
    {
        var sql = command.CommandText;

        return sql.TrimStart().StartsWith(
                   "UPDATE \"AccountSecurityNotifications\"",
                   StringComparison.OrdinalIgnoreCase) &&
               sql.Contains(
                   "\"LeaseId\"",
                   StringComparison.OrdinalIgnoreCase) &&
               sql.Contains(
                   "\"LeaseExpiresAt\"",
                   StringComparison.OrdinalIgnoreCase);
    }
}
