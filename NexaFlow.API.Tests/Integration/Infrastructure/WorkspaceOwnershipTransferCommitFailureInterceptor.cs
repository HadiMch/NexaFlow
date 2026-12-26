using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class WorkspaceOwnershipTransferCommitFailureInterceptor
    : DbTransactionInterceptor
{
    public bool Triggered { get; private set; }

    public override ValueTask<InterceptionResult>
        TransactionCommittingAsync(
            DbTransaction transaction,
            TransactionEventData eventData,
            InterceptionResult result,
            CancellationToken cancellationToken = default)
    {
        Triggered = true;

        throw new InvalidOperationException(
            "Simulated ownership response commit failure.");
    }
}
