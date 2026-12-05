using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

internal sealed class AccountRegistrationDeliveryClaimTestHelper
    : IAsyncDisposable
{
    public static readonly DateTime Now =
        new(2001, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    public AuthenticationTestFixture Fixture { get; } = new();

    public AccountRegistrationDeliveryOptions Settings { get; } = new();

    public AccountRegistrationDeliveryClaimService CreateService(
        AppDbContext? db = null,
        DateTime? now = null)
    {
        return new AccountRegistrationDeliveryClaimService(
            db ?? Fixture.Db,
            new FixedClock(new DateTimeOffset(now ?? Now)),
            Microsoft.Extensions.Options.Options.Create(Settings));
    }

    public AccountRegistrationDeliveryCompletionService CreateCompletion(
        DateTime? now = null,
        AppDbContext? db = null)
    {
        return new AccountRegistrationDeliveryCompletionService(
            db ?? Fixture.Db,
            new FixedClock(new DateTimeOffset(now ?? Now)));
    }

    public AccountRegistrationDeliveryFailureService CreateFailure(
        DateTime? now = null,
        AppDbContext? db = null)
    {
        return new AccountRegistrationDeliveryFailureService(
            db ?? Fixture.Db,
            new FixedClock(new DateTimeOffset(now ?? Now)),
            Microsoft.Extensions.Options.Options.Create(Settings));
    }

    public AccountRegistrationDeliveryRecoveryService CreateRecovery(
        DateTime? now = null,
        AppDbContext? db = null)
    {
        return new AccountRegistrationDeliveryRecoveryService(
            db ?? Fixture.Db,
            new FixedClock(new DateTimeOffset(now ?? Now)),
            Microsoft.Extensions.Options.Options.Create(Settings));
    }

    public AccountRegistrationDeliveryReconciliationService CreateReconciliation(
        DateTime? now = null,
        AppDbContext? db = null)
    {
        return new AccountRegistrationDeliveryReconciliationService(
            db ?? Fixture.Db,
            new FixedClock(new DateTimeOffset(now ?? Now)),
            Microsoft.Extensions.Options.Options.Create(Settings));
    }

    public AccountRegistrationDeliveryRetentionService CreateRetention(
        DateTime? now = null,
        AppDbContext? db = null)
    {
        return new AccountRegistrationDeliveryRetentionService(
            db ?? Fixture.Db,
            Microsoft.Extensions.Options.Options.Create(Settings),
            new FixedClock(new DateTimeOffset(now ?? Now)));
    }

    public async Task EnsureQueueIsolatedAsync()
    {
        Assert.False(await Fixture.Db.AccountRegistrationDeliveries
            .WhereRegistrationEligible(Now)
            .AnyAsync(item =>
                item.Status == AccountRegistrationDeliveryStatus.Pending &&
                item.NextAttemptAt <= Now));
    }

    public async Task<AccountRegistrationDelivery> SeedAsync(
        int dueOffset = 0,
        int createdOffset = -600,
        int attempts = 0,
        Guid? id = null,
        Action<ApplicationUser, PendingAccountRegistration,
            AccountRegistrationDelivery>? configure = null)
    {
        var user = await Fixture.CreateUserAsync(
            "registration-claim",
            emailConfirmed: false);

        var registration =
            RegistrationPersistenceTestHelper.CreateRequest(user);

        registration.CreatedAt = Now.AddSeconds(createdOffset);
        registration.ExpiresAt = Now.AddMinutes(30);
        registration.SecurityStamp = user.SecurityStamp!;

        var delivery =
            AccountRegistrationDeliveryTestHelper.CreateDelivery(
                registration);

        delivery.Id = id ?? Guid.NewGuid();
        delivery.NextAttemptAt = Now.AddSeconds(dueOffset);
        delivery.AttemptCount = attempts;

        if (attempts > 0)
        {
            delivery.LastAttemptAt = registration.CreatedAt.AddSeconds(1);
        }

        configure?.Invoke(user, registration, delivery);

        Fixture.Db.PendingAccountRegistrations.Add(registration);
        Fixture.Db.AccountRegistrationDeliveries.Add(delivery);

        await Fixture.Db.SaveChangesAsync();

        Fixture.Db.ChangeTracker.Clear();

        return delivery;
    }

    public Task<AccountRegistrationDelivery> ReloadAsync(Guid id)
    {
        return Fixture.Db.AccountRegistrationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == id);
    }

    public ValueTask DisposeAsync() => Fixture.DisposeAsync();

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
