using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class WorkspaceInvitationResponseFailureInterceptor
    : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>>
        SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
    {
        if (eventData.Context?.ChangeTracker
            .Entries<WorkspaceMembership>()
            .Any(entry => entry.State == EntityState.Added) == true)
        {
            throw new InvalidOperationException(
                "Simulated invitation membership persistence failure.");
        }

        return ValueTask.FromResult(result);
    }
}
