using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NexaFlow.API.Data;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Email;
using NexaFlow.API.Tests.Helpers.Email;

namespace NexaFlow.API.Tests.Integration.Account;

internal sealed class AccountRegistrationDeliveryBatchTestHelper
    : IAsyncDisposable
{
    public AccountRegistrationDeliveryPreparationTestHelper Preparation
        { get; } = new();

    public TestEmailSender Sender { get; } = new();

    public AccountRegistrationDeliveryOptions Settings =>
        Preparation.Queue.Settings;

    public ServiceProvider CreateProvider(DateTime? now = null)
    {
        Settings.Enabled = true;

        var services = new ServiceCollection();

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(
                Preparation.Queue.Fixture.Db.Database
                    .GetConnectionString()!));

        services.AddSingleton<TimeProvider>(
            new FixedClock(new DateTimeOffset(
                now ?? AccountRegistrationDeliveryClaimTestHelper.Now)));

        services.AddSingleton(
            Microsoft.Extensions.Options.Options.Create(Settings));

        services.AddSingleton(
            Microsoft.Extensions.Options.Options.Create(
                new AccountRegistrationOptions
                {
                    Enabled = true
                }));

        services.AddSingleton(
            Microsoft.Extensions.Options.Options.Create(
                new AccountSecurityOptions
                {
                    FrontendBaseUrl = "https://localhost:5173"
                }));

        services.AddSingleton(Preparation.Tokens);
        services.AddSingleton(Preparation.Protector);
        services.AddSingleton<IEmailSender>(Sender);

        services.AddSingleton<
            Microsoft.Extensions.Logging.ILogger<
                AccountRegistrationDeliveryProcessor>>(
            NullLogger<AccountRegistrationDeliveryProcessor>.Instance);

        services.AddScoped<AccountVerificationLinkBuilder>();
        services.AddScoped<AccountRegistrationEmailMessageFactory>();

        services.AddScoped<AccountRegistrationDeliveryClaimService>();
        services.AddScoped<AccountRegistrationDeliveryEligibilityService>();
        services.AddScoped<AccountRegistrationDeliveryPreparationService>();
        services.AddScoped<AccountRegistrationDeliveryCompletionService>();
        services.AddScoped<AccountRegistrationDeliveryFailureService>();
        services.AddScoped<AccountRegistrationDeliveryRecoveryService>();
        services.AddScoped<AccountRegistrationDeliveryReconciliationService>();
        services.AddScoped<AccountRegistrationDeliveryRetentionService>();
        services.AddScoped<AccountRegistrationDeliveryProcessor>();

        services.AddSingleton<AccountRegistrationDeliveryBatchProcessor>();

        return services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true,
                ValidateOnBuild = true
            });
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    public ValueTask DisposeAsync() => Preparation.DisposeAsync();
}
