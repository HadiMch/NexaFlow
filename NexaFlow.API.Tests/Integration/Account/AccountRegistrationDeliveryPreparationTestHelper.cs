using NexaFlow.API.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

internal sealed class AccountRegistrationDeliveryPreparationTestHelper
    : IAsyncDisposable
{
    public AccountRegistrationDeliveryClaimTestHelper Queue { get; } =
        new();

    public AccountRegistrationTokenService Tokens { get; } =
        new(new AccountVerificationTokenService());

    public AccountRegistrationTokenProtector Protector { get; }

    public AccountRegistrationDeliveryPreparationTestHelper()
    {
        Protector = new AccountRegistrationTokenProtector(
            new EphemeralDataProtectionProvider(),
            Tokens);
    }

    public AccountRegistrationDeliveryEligibilityService CreateEligibility(
        DateTime? now = null,
        AppDbContext? db = null)
    {
        return new AccountRegistrationDeliveryEligibilityService(
            db ?? Queue.Fixture.Db,
            CreateClock(now));
    }

    public AccountRegistrationDeliveryPreparationService CreatePreparation(
        DateTime? now = null,
        AppDbContext? db = null)
    {
        var options = Microsoft.Extensions.Options.Options.Create(
            new AccountSecurityOptions
            {
                FrontendBaseUrl = "https://localhost:5173"
            });

        var messages = new AccountRegistrationEmailMessageFactory(
            new AccountVerificationLinkBuilder(options),
            Tokens);

        return new AccountRegistrationDeliveryPreparationService(
            CreateEligibility(now, db),
            Protector,
            Tokens,
            messages,
            CreateClock(now));
    }

    public async Task<(
        AccountRegistrationDelivery Delivery,
        string Token)> SeedPendingAsync(
            Action<PendingAccountRegistration,
                AccountRegistrationDelivery, string>? configure = null,
            bool ensureIsolation = true)
    {
        if (ensureIsolation)
        {
            await Queue.EnsureQueueIsolatedAsync();
        }

        var item = await Queue.SeedAsync();

        var delivery = await Queue.Fixture.Db
            .AccountRegistrationDeliveries
            .Include(value => value.Registration)
            .SingleAsync(value => value.Id == item.Id);

        var token = Tokens.GenerateToken();

        delivery.Registration.TokenHash = Tokens.HashToken(token);

        delivery.ProtectedToken = Protector.Protect(
            delivery.RegistrationId, token);

        configure?.Invoke(delivery.Registration, delivery, token);

        await Queue.Fixture.Db.SaveChangesAsync();

        Queue.Fixture.Db.ChangeTracker.Clear();

        return (
            await Queue.ReloadAsync(item.Id),
            token);
    }

    public async Task<(
        AccountRegistrationDelivery Delivery,
        AccountRegistrationDeliveryClaim Claim,
        string Token)> SeedAndClaimAsync(
            Action<PendingAccountRegistration,
                AccountRegistrationDelivery, string>? configure = null)
    {
        var seeded = await SeedPendingAsync(configure);

        var claim = await Queue.CreateService().ClaimNextAsync();

        Assert.NotNull(claim);
        Assert.Equal(seeded.Delivery.Id, claim.DeliveryId);

        return (
            await Queue.ReloadAsync(seeded.Delivery.Id),
            claim,
            seeded.Token);
    }

    public AccountRegistrationDeliveryProcessor CreateProcessor(
        NexaFlow.API.Services.Email.IEmailSender sender,
        DateTime? now = null,
        AppDbContext? db = null)
    {
        return new AccountRegistrationDeliveryProcessor(
            Queue.CreateService(db, now),
            CreatePreparation(now, db),
            CreateEligibility(now, db),
            Queue.CreateCompletion(now, db),
            Queue.CreateFailure(now, db),
            sender,
            CreateClock(now),
            Microsoft.Extensions.Logging.Abstractions
                .NullLogger<AccountRegistrationDeliveryProcessor>.Instance);
    }


    private static TimeProvider CreateClock(DateTime? now)
    {
        return new FixedClock(new DateTimeOffset(
            now ?? AccountRegistrationDeliveryClaimTestHelper.Now));
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    public ValueTask DisposeAsync() => Queue.DisposeAsync();
}
