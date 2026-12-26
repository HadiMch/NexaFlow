using NexaFlow.API.Services.Passkeys;

using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Helpers.Email;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed partial class AuthenticationTestFixture : IAsyncDisposable
{
    public const string Password = "NexaFlowTest!2026Secure";

    private readonly NexaFlowWebApplicationFactory _factory;
    private readonly IServiceScope _scope;

    private readonly List<string> _createdUserIds = [];
    private readonly List<Guid> _createdWorkspaceIds = [];

    public AppDbContext Db { get; }
    public UserManager<ApplicationUser> Users { get; }
    public HttpClient Client { get; }

    public QueryCountingInterceptor QueryCounter => _factory.QueryCounter;
    public string ProfilePhotoStoragePath => _factory.ProfilePhotoStoragePath;
    public TestEmailSender EmailSender =>
    _factory.EmailSender;

    public EmailChangeRequestService EmailChangeRequests =>
        _scope.ServiceProvider
            .GetRequiredService<EmailChangeRequestService>();
    public HttpClient CreateCookieReplayClient()
    {
        return _factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                HandleCookies = false,
                AllowAutoRedirect = false
            });
    }

    public IServiceScope CreateIndependentScope()
    {
        return _factory.Services.CreateScope();
    }

    public EmailChangeConcurrencyInterceptor EmailChangeConcurrency =>
        _factory.EmailChangeConcurrency;

    public AccountSecurityNotificationConcurrencyInterceptor NotificationConcurrency =>
        _factory.NotificationConcurrency;

    public PasswordResetConcurrencyInterceptor PasswordResetConcurrency =>
        _factory.PasswordResetConcurrency;
    public AccountWorkspaceLifecycleConcurrencyInterceptor
        AccountWorkspaceLifecycleConcurrency =>
            _factory.AccountWorkspaceLifecycleConcurrency;

    public AuthenticationTestFixture(
        bool enablePasswordResetSubmission = false,
        bool enableMultiAccountAuthentication = false,
        bool allowInvitationTestQueue = true,
        bool enableAccountRegistration = false,
        bool enableAccountMfa = false,
        bool enableAccountPasskeys = false,
        IAccountPasskeyAssertionVerifier? passkeyAssertionVerifier = null,
        bool enableExternalAuthentication = false,
        bool enableAiConversations = false,
        AiTestStreamingProvider? aiStreamingProvider = null)
    {
        _factory = new NexaFlowWebApplicationFactory(
            enableTestAuthentication: false,
            enablePasswordResetSubmission: enablePasswordResetSubmission,
            enableMultiAccountAuthentication: enableMultiAccountAuthentication,
            allowInvitationTestQueue: allowInvitationTestQueue,
            enableAccountRegistration: enableAccountRegistration,
            enableAccountMfa: enableAccountMfa,
            enableAccountPasskeys: enableAccountPasskeys,
            passkeyAssertionVerifier: passkeyAssertionVerifier,
            enableExternalAuthentication: enableExternalAuthentication,
            enableAiConversations: enableAiConversations)
        {
            AiStreamingProvider = aiStreamingProvider
        };

        _scope = _factory.Services.CreateScope();

        Db = _scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        Users = _scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        Client = _factory.CreateClient(
            new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"),
                HandleCookies = true,
                AllowAutoRedirect = false
            });
    }

    public async Task<ApplicationUser> ReloadUserAsync(
        string userId)
    {
        Db.ChangeTracker.Clear();

        var user = await Users.FindByIdAsync(userId);

        Assert.NotNull(user);

        return user;
    }


    private sealed class CsrfResponse
    {
        public string Token { get; set; } = string.Empty;
    }
}
