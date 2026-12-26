using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Mfa;

namespace NexaFlow.API.Extensions;

public static class AccountMfaModuleExtensions
{
    public static IServiceCollection AddAccountMfaModule(
        this IServiceCollection services)
    {
        services.AddOptions<AccountMfaOptions>()
            .BindConfiguration(AccountMfaOptions.SectionName)
            .ValidateOnStart();

        services.AddSingleton<
            IValidateOptions<AccountMfaKeyOptions>,
            AccountMfaKeyOptionsValidator>();

        services.AddOptions<AccountMfaKeyOptions>()
            .BindConfiguration(AccountMfaKeyOptions.SectionName)
            .ValidateOnStart();

        services.AddSingleton<AccountMfaKeyProviderFactory>();

        services.AddSingleton<AccountMfaKeyProvider>(
            provider => provider
                .GetRequiredService<AccountMfaKeyProviderFactory>()
                .Create());

        services.AddSingleton<AccountMfaKeyProtector>(
            provider => new AccountMfaKeyProtector(
                provider.GetRequiredService<
                    AccountMfaKeyProvider>().Provider));

        services.AddSingleton<AccountMfaAuthenticatorKeyService>();
        services.AddSingleton<AccountMfaRecoveryCodeService>();
        services.AddSingleton<AccountMfaChallengeTokenService>();
        services.AddSingleton<AccountMfaTotpService>();
        services.AddScoped<AccountMfaEnrollmentFactory>();

        services.AddHostedService<AccountMfaKeyStartupValidator>();

        services.AddScoped<AccountMfaAccountLock>();
        services.AddScoped<AccountMfaSessionEligibility>();
        services.AddScoped<AccountMfaReauthenticationService>();
        services.AddScoped<AccountMfaRecoveryCodeWriter>();
        services.AddScoped<AccountMfaTransaction>();
        services.AddScoped<AccountMfaEnrollmentService>();
        services.AddScoped<AccountMfaEnrollmentConfirmationService>();

        services.AddScoped<AccountMfaChallengeIssuanceService>();
        services.AddScoped<AccountMfaChallengeRetentionService>();
        services.AddSingleton<AccountMfaChallengeEligibility>();
        services.AddScoped<AccountMfaRecoveryCodeConsumer>();
        services.AddScoped<AccountMfaAuthenticatorVerifier>();
        services.AddScoped<AccountMfaChallengeFailureService>();

        services.AddScoped<AccountMfaLoginCompletionService>();

        services.AddScoped<AccountMfaStatusService>();

        services.AddScoped<AccountMfaManagementService>();

        return services;
    }
}
