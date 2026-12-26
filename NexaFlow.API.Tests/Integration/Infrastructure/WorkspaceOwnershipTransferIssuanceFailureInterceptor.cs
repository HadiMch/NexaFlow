using Microsoft.EntityFrameworkCore.Diagnostics;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class WorkspaceOwnershipTransferIssuanceFailureInterceptor
    : SaveChangesInterceptor
{
    private bool transferDetected;

    public bool Triggered { get; private set; }

    public override ValueTask<InterceptionResult<int>>
        SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
    {
        transferDetected = eventData.Context?.ChangeTracker
            .Entries<WorkspaceOwnershipTransfer>()
            .Any(entry => entry.State ==
                Microsoft.EntityFrameworkCore.EntityState.Added)
            == true;

        return ValueTask.FromResult(result);
    }

    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        if (transferDetected)
        {
            Triggered = true;

            throw new InvalidOperationException(
                "Simulated ownership transfer persistence failure.");
        }

        return ValueTask.FromResult(result);
    }
}
