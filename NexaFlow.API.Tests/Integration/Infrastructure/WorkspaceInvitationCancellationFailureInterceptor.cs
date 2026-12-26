using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class WorkspaceInvitationCancellationFailureInterceptor
    : DbCommandInterceptor
{
    public override ValueTask<InterceptionResult<int>>
        NonQueryExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
    {
        if (command.CommandText.Contains(
                "UPDATE \"WorkspaceInvitationDeliveries\"",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Simulated invitation delivery cancellation failure.");
        }

        return ValueTask.FromResult(result);
    }
}
