using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Tests.Integration.Account;

internal static class AccountSecurityNotificationBatchTestHelper
{
    public static ServiceProvider CreateProvider(
        AccountSecurityNotificationClaimTestHelper test)
    {
        var services = new ServiceCollection();

        var connectionString = test.Fixture.Db.Database
            .GetConnectionString()
            ?? throw new InvalidOperationException(
                "Test database connection is unavailable.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddLogging();

        services.AddSingleton<TimeProvider>(
            new FixedClock(new DateTimeOffset(
                AccountSecurityNotificationClaimTestHelper.Now)));

        services.AddSingleton<
            IOptions<AccountSecurityNotificationOptions>>(
            Microsoft.Extensions.Options.Options.Create(
                test.Settings));

        services.AddSingleton<IEmailSender>(
            test.Fixture.EmailSender);

        services.AddSingleton<
            AccountSecurityNotificationMessageFactory>();

        services.AddScoped<
            AccountSecurityNotificationClaimService>();

        services.AddScoped<
            AccountSecurityNotificationLeaseService>();

        services.AddScoped<
            AccountSecurityNotificationCompletionService>();

        services.AddScoped<
            AccountSecurityNotificationFailureService>();

        services.AddScoped<
            AccountSecurityNotificationRetryDelayCalculator>();

        services.AddScoped<
            AccountSecurityNotificationRecoveryService>();

        services.AddScoped<
            AccountSecurityNotificationProcessor>();

        services.AddSingleton<
            AccountSecurityNotificationBatchProcessor>();

        services.AddScoped<AccountSecurityNotificationRetentionService>();

        services.AddScoped<AccountSecurityNotificationReconciliationService>();

        return services.BuildServiceProvider(
            new ServiceProviderOptions
            {
                ValidateScopes = true,
                ValidateOnBuild = true
            });
    }

    private sealed class FixedClock(DateTimeOffset now)
        : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
