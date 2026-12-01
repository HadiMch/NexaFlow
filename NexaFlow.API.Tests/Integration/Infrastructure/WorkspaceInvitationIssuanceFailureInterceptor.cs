using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class WorkspaceInvitationIssuanceFailureInterceptor
    : SaveChangesInterceptor
{
    public bool Triggered { get; private set; }

    public override ValueTask<InterceptionResult<int>>
        SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
    {
        if (eventData.Context?.ChangeTracker
                .Entries<WorkspaceInvitationDelivery>()
                .Any(entry => entry.State == EntityState.Added)
            == true)
        {
            Triggered = true;

            throw new InvalidOperationException(
                "Simulated invitation delivery persistence failure.");
        }

        return ValueTask.FromResult(result);
    }
}
