using NexaFlow.API.Services.Passkeys;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using NexaFlow.API.Data;
using NexaFlow.API.Extensions;
using NexaFlow.API.Services.Email;
using NexaFlow.API.Tests.Helpers;
using NexaFlow.API.Tests.Helpers.Email;
using Npgsql;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public partial class NexaFlowWebApplicationFactory
{
    private void ConfigureTestDependencies(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<
                DbContextOptions<AppDbContext>>();

            services.AddDbContext<AppDbContext>(
                options =>
                {
                    options.UseNpgsql(
                        TestConnectionString);

                    options.AddInterceptors(
                        QueryCounter,
                        EmailChangeConcurrency,
                        NotificationConcurrency,
                        PasswordResetConcurrency,
                        SecurityEventFailure,

                        NotificationFailure,
                        PasswordConcurrency,
                        VerificationIssuanceConcurrency,
                        VerificationDeliveryConcurrency,
                        SessionConcurrency,
                        AccountWorkspaceLifecycleConcurrency,
                        PasskeyEnrollmentConcurrency,
                        PasskeyRevocationConcurrency);
                });

            if (_enablePasswordResetSubmission)
            {
                var workerRegistration = services.Single(
                    descriptor =>
                        descriptor.ServiceType ==
                            typeof(IHostedService) &&
                        descriptor.ImplementationType ==
                            typeof(NexaFlow.API.Services.Account.PasswordResetRequestWorker));

                services.Remove(workerRegistration);
            }

            ConfigureRegistrationTestDependencies(services);
            ConfigureAiConversationTestDependencies(services);
            ConfigureMfaTestDependencies(services);
            if (_enableExternalAuthentication)
            {
                services.AddSingleton<Microsoft.AspNetCore.Hosting.IStartupFilter, ExternalAuthenticationTestStartupFilter>();
            }

            if (_passkeyAssertionVerifier is not null)
            {
                services.RemoveAll<IAccountPasskeyAssertionVerifier>();
                services.AddSingleton<IAccountPasskeyAssertionVerifier>(
                    _passkeyAssertionVerifier);
            }

            services.RemoveAll<IEmailSender>();

            services.AddSingleton<IEmailSender>(
                EmailSender);

            if (_enableMultiAccountAuthentication)
            {
                services.AddMultiAccountAuthentication();
            }

            if (_enableTestAuthentication)
            {
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme =
                        TestAuthenticationHandler
                            .SchemeName;

                    options.DefaultChallengeScheme =
                        TestAuthenticationHandler
                            .SchemeName;

                    options.DefaultForbidScheme =
                        TestAuthenticationHandler
                            .SchemeName;
                })
                .AddScheme<
                    AuthenticationSchemeOptions,
                    TestAuthenticationHandler>(
                    TestAuthenticationHandler.SchemeName,
                    _ => { });
            }
        });
    }
}
