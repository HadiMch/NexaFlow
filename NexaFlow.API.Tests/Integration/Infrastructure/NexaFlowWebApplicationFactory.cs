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
using NexaFlow.API.Services.Email;
using NexaFlow.API.Tests.Helpers;
using NexaFlow.API.Tests.Helpers.Email;
using Npgsql;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public class NexaFlowWebApplicationFactory
    : WebApplicationFactory<Program>
{
    private readonly bool _enableTestAuthentication;

    public QueryCountingInterceptor QueryCounter { get; } =
        new();

    public EmailChangeConcurrencyInterceptor
        EmailChangeConcurrency { get; } = new();

    public AccountSecurityNotificationConcurrencyInterceptor
        NotificationConcurrency { get; } = new();

    public TestEmailSender EmailSender { get; } =
        new();

    public string TestConnectionString { get; }

    public NexaFlowWebApplicationFactory(
        bool enableTestAuthentication = false)
    {
        _enableTestAuthentication =
            enableTestAuthentication;

        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<NexaFlowWebApplicationFactory>(
                optional: false)
            .Build();

        TestConnectionString =
            TestDatabaseSafety.ValidateConnection(
                configuration.GetConnectionString(
                    "TestConnection"));

        var connection = new NpgsqlConnectionStringBuilder(
            TestConnectionString);

        if (connection.Host != "localhost" &&
            connection.Host != "127.0.0.1")
        {
            throw new InvalidOperationException(
                "Integration tests require local PostgreSQL.");
        }
    }

    protected override IHost CreateHost(
        IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        try
        {
            TestDatabaseInitializer.Initialize(
                host.Services);

            QueryCounter.Reset();

            return host;
        }
        catch
        {
            host.Dispose();

            throw;
        }
    }

    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration(
            (_, configuration) =>
            {
                configuration.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:DefaultConnection"] =
                            TestConnectionString,

                        ["Email:Enabled"] = "false",

                        ["AccountSecurityNotifications:Enabled"] =
                            "false",

                        ["AccountSecurity:FrontendBaseUrl"] =
                            "https://localhost:5173"
                    });
            });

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
                        NotificationConcurrency);
                });

            services.RemoveAll<IEmailSender>();

            services.AddSingleton<IEmailSender>(
                EmailSender);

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