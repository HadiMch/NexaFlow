using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public sealed class AccountRegistrationSubmissionFailureInterceptor(
    string stage)
    : SaveChangesInterceptor
{
    public int Failures { get; private set; }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        var context = eventData.Context;

        if (context is not null)
        {
            var fail = stage switch
            {
                "account" => context.ChangeTracker
                    .Entries<ApplicationUser>()
                    .Any(entry => entry.State == EntityState.Added),

                "verification" => context.ChangeTracker
                    .Entries<PendingAccountRegistration>()
                    .Any(entry => entry.State == EntityState.Added),

                "delivery" => context.ChangeTracker
                    .Entries<AccountRegistrationDelivery>()
                    .Any(entry => entry.State == EntityState.Added),

                _ => false
            };

            if (fail)
            {
                Failures++;

                throw new InvalidOperationException(
                    "Simulated registration persistence failure.");
            }
        }

        return base.SavingChangesAsync(
            eventData, result, cancellationToken);
    }
}
