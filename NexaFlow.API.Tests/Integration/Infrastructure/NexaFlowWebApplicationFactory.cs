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
using NexaFlow.API.Services.Email;
using NexaFlow.API.Tests.Helpers;
using NexaFlow.API.Tests.Helpers.Email;
using Npgsql;

namespace NexaFlow.API.Tests.Integration.Infrastructure;

public partial class NexaFlowWebApplicationFactory
    : WebApplicationFactory<Program>
{
    private readonly bool _enableTestAuthentication;
    private readonly bool _enablePasswordResetSubmission;
    private readonly bool _enableMultiAccountAuthentication;
    private readonly bool _allowInvitationTestQueue;
    private readonly bool _enableAccountRegistration;
    private readonly bool _enableAccountMfa;
    private readonly bool _enableAccountPasskeys;
    private readonly bool _enableExternalAuthentication;
    private readonly bool _enableAiConversations;
    private readonly bool? _enableAiStreaming;
    private readonly bool _enableAiBusinessContext;
    private readonly IAccountPasskeyAssertionVerifier? _passkeyAssertionVerifier;

    public QueryCountingInterceptor QueryCounter { get; } =
        new();

    public EmailChangeConcurrencyInterceptor
        EmailChangeConcurrency
    { get; } = new();

    public AccountSecurityNotificationConcurrencyInterceptor
        NotificationConcurrency
    { get; } = new();

    public TestEmailSender EmailSender { get; } =
        new();

    public PasswordResetConcurrencyInterceptor
        PasswordResetConcurrency
    { get; } = new();

    public string TestConnectionString { get; }

    public string ProfilePhotoStoragePath { get; }

    public NexaFlowWebApplicationFactory(
        bool enableTestAuthentication = false,
        bool enablePasswordResetSubmission = false,
        bool enableMultiAccountAuthentication = false,
        bool allowInvitationTestQueue = true,
        bool enableAccountRegistration = false,
        bool enableAccountMfa = false,
        bool enableAccountPasskeys = false,
        IAccountPasskeyAssertionVerifier? passkeyAssertionVerifier = null,
        bool enableExternalAuthentication = false,
        bool enableAiConversations = false,
        bool? enableAiStreaming = null,
        bool enableAiBusinessContext = false)
    {
        _enableTestAuthentication =
            enableTestAuthentication;

        _enablePasswordResetSubmission = enablePasswordResetSubmission;

        _enableMultiAccountAuthentication =
            enableMultiAccountAuthentication;

        _allowInvitationTestQueue = allowInvitationTestQueue;
        _enableAccountRegistration = enableAccountRegistration;
        _enableAccountMfa = enableAccountMfa;
        _enableAccountPasskeys = enableAccountPasskeys;
        _passkeyAssertionVerifier = passkeyAssertionVerifier;

        _enableExternalAuthentication = enableExternalAuthentication;
        _enableAiConversations = enableAiConversations;
        _enableAiStreaming = enableAiStreaming;
        _enableAiBusinessContext = enableAiBusinessContext;

        ProfilePhotoStoragePath = Path.Combine(
            Path.GetTempPath(),
            "NexaFlowProfilePhotoTests",
            Guid.NewGuid().ToString("N"));

        if (enableTestAuthentication &&
            enableMultiAccountAuthentication)
        {
            throw new ArgumentException(
                "Multi-account authentication requires real Identity authentication.");
        }

        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<NexaFlowWebApplicationFactory>(
                optional: true)
            .AddEnvironmentVariables()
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

                        ["AccountProfilePhoto:StoragePath"] =
                            ProfilePhotoStoragePath,
                        ["Email:Enabled"] = "false",

                        ["WorkspaceInvitationDelivery:Enabled"] = "false",
                        ["WorkspaceInvitations:AllowTestQueue"] =
                            _allowInvitationTestQueue ? "true" : "false",

                        ["AccountSecurityNotifications:Enabled"] =
                            "false",

                        ["AccountSecurity:PasswordResetEnabled"] =
                            _enablePasswordResetSubmission ? "true" : "false",

                        ["AccountPasskeys:Enabled"] = _enableAccountPasskeys ? "true" : "false",
                        ["AccountPasskeys:ServerDomain"] = "localhost",
                        ["AccountPasskeys:ServerName"] = "NexaFlow Tests",
                        ["AccountPasskeys:Origins:0"] = "https://localhost",

                        ["ExternalAuthentication:Google:Enabled"] = _enableExternalAuthentication ? "true" : "false",
                        ["ExternalAuthentication:Google:ClientId"] = _enableExternalAuthentication ? "google-test-client" : "",
                        ["ExternalAuthentication:Google:ClientSecret"] = _enableExternalAuthentication ? "google-test-secret" : "",
                        ["ExternalAuthentication:Microsoft:Enabled"] = _enableExternalAuthentication ? "true" : "false",
                        ["ExternalAuthentication:Microsoft:ClientId"] = _enableExternalAuthentication ? "microsoft-test-client" : "",
                        ["ExternalAuthentication:Microsoft:ClientSecret"] = _enableExternalAuthentication ? "microsoft-test-secret" : "",

                        ["AccountSecurity:FrontendBaseUrl"] =
                            "https://localhost:5173"
                    });
            });

        ConfigureTestDependencies(builder);
    }
}
