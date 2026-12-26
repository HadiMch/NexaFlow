using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class AccountRegistrationConfirmationFailureInterceptor(
    string stage)
    : SaveChangesInterceptor
{
    public int Failures { get; private set; }

    public override ValueTask<InterceptionResult<int>>
        SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
    {
        var context = eventData.Context;

        if (context is not null)
        {
            var fail = stage switch
            {
                "identity" => context.ChangeTracker
                    .Entries<ApplicationUser>()
                    .Any(entry =>
                        entry.State == EntityState.Modified &&
                        entry.Entity.EmailConfirmed),

                "workspace" => context.ChangeTracker
                    .Entries<Workspace>()
                    .Any(entry =>
                        entry.State == EntityState.Added),

                "membership" => context.ChangeTracker
                    .Entries<WorkspaceMembership>()
                    .Any(entry =>
                        entry.State == EntityState.Added),

                _ => false
            };

            if (fail)
            {
                Failures++;

                throw new InvalidOperationException(
                    "Simulated registration confirmation failure.");
            }
        }

        return base.SavingChangesAsync(
            eventData, result, cancellationToken);
    }
}
