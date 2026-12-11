using Fido2NetLib;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Passkeys;

namespace NexaFlow.API.Extensions;

public static class AccountPasskeyModuleExtensions
{
    public static IServiceCollection AddAccountPasskeyModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<
            IValidateOptions<AccountPasskeyOptions>,
            AccountPasskeyOptionsValidator>();

        services.AddOptions<AccountPasskeyOptions>()
            .BindConfiguration(AccountPasskeyOptions.SectionName)
            .ValidateOnStart();

        services.AddFido2(options =>
        {
            var settings = configuration
                .GetSection(AccountPasskeyOptions.SectionName)
                .Get<AccountPasskeyOptions>() ?? new();

            options.RPID = settings.ServerDomain;
            options.RPName = settings.ServerName;
            options.Origins = new HashSet<string>(
                settings.Origins,
                StringComparer.OrdinalIgnoreCase);
        });

        services.AddScoped<AccountPasskeyEnrollmentService>();
        services.AddScoped<AccountPasskeyEnrollmentCompletionService>();
        services.AddScoped<AccountPasskeyManagementService>();
        services.AddScoped<AccountPasskeyAuthenticationChallengeService>();
        services.AddScoped<AccountPasskeyDeactivationChallengeService>();
        services.AddScoped<IAccountPasskeyAssertionVerifier, Fido2AccountPasskeyAssertionVerifier>();
        services.AddScoped<AccountPasskeyAuthenticationService>();

        return services;
    }
}
