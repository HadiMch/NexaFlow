using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class WorkspaceBusinessMutationCancellationInterceptor(
    CancellationTokenSource cancellation)
    : SaveChangesInterceptor
{
    private bool customerDetected;

    public bool Triggered { get; private set; }

    public override ValueTask<InterceptionResult<int>>
        SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
    {
        customerDetected = eventData.Context?
            .ChangeTracker
            .Entries<Customer>()
            .Any(entry => entry.State == EntityState.Added)
            == true;

        return ValueTask.FromResult(result);
    }

    public override ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        if (customerDetected)
        {
            Triggered = true;
            cancellation.Cancel();
        }

        return ValueTask.FromResult(result);
    }
}
