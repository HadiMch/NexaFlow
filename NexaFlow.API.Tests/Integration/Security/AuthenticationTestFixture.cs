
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

public sealed class AuthenticationTestFixture : IAsyncDisposable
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

    public AuthenticationTestFixture()
    {
        _factory = new NexaFlowWebApplicationFactory(
            enableTestAuthentication: false);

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

    public async Task AssertDatabaseReadyAsync()
    {
        Assert.Empty(
            await Db.Database.GetPendingMigrationsAsync());
    }

    public async Task<ApplicationUser> CreateUserAsync(
        string prefix,
        bool emailConfirmed = true,
        bool isActive = true)
    {
        var email =
            $"{prefix}-{Guid.NewGuid():N}@example.com";

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = emailConfirmed,
            IsActive = isActive,
            LockoutEnabled = true
        };

        var result = await Users.CreateAsync(
            user,
            Password);

        Assert.True(
            result.Succeeded,
            string.Join(", ",
                result.Errors.Select(e => e.Description)));

        _createdUserIds.Add(user.Id);

        return user;
    }

    public async Task<Workspace> CreateWorkspaceAsync(
        ApplicationUser user)
    {
        if (!_createdUserIds.Contains(user.Id))
        {
            throw new InvalidOperationException(
                "The workspace user must belong to this test.");
        }

        var workspace = new Workspace
        {
            Name = $"Authentication Test {Guid.NewGuid():N}"
        };

        Db.Workspaces.Add(workspace);

        Db.WorkspaceMemberships.Add(
            new WorkspaceMembership
            {
                UserId = user.Id,
                Workspace = workspace,
                Role = WorkspaceRole.Member
            });

        await Db.SaveChangesAsync();

        _createdWorkspaceIds.Add(workspace.Id);

        return workspace;
    }

    public void SelectWorkspace(Guid workspaceId)
    {
        Client.DefaultRequestHeaders.Remove("X-Workspace-Id");

        Client.DefaultRequestHeaders.Add(
            "X-Workspace-Id",
            workspaceId.ToString());
    }

    public async Task<string> GetCsrfAsync()
    {
        using var response =
            await Client.GetAsync("/api/auth/csrf");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<CsrfResponse>();

        Assert.NotNull(result);
        Assert.False(string.IsNullOrWhiteSpace(result.Token));

        return result.Token;
    }

    public async Task<HttpResponseMessage> LoginAsync(
        string csrfToken,
        string email,
        string password = Password)
    {
        return await PostWithCsrfAsync(
            "/api/auth/login",
            csrfToken,
            new
            {
                Email = email,
                Password = password
            });
    }

    public async Task<HttpResponseMessage> PostWithCsrfAsync(
        string endpoint,
        string csrfToken,
        object? body = null)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            endpoint);

        request.Headers.Add(
            "X-CSRF-TOKEN",
            csrfToken);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return await Client.SendAsync(request);
    }

    public async Task<ApplicationUser> ReloadUserAsync(
        string userId)
    {
        Db.ChangeTracker.Clear();

        var user = await Users.FindByIdAsync(userId);

        Assert.NotNull(user);

        return user;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            Db.ChangeTracker.Clear();

            foreach (var workspaceId in _createdWorkspaceIds)
            {
                await Db.WorkspaceMemberships
                    .Where(m => m.WorkspaceId == workspaceId)
                    .ExecuteDeleteAsync();

                await Db.Workspaces
                    .Where(w => w.Id == workspaceId)
                    .ExecuteDeleteAsync();
            }

            foreach (var userId in _createdUserIds)
            {
                await Db.AccountSecurityNotifications
                    .Where(item => item.UserId == userId)
                    .ExecuteDeleteAsync();

                var user = await Users.FindByIdAsync(userId);

                if (user is null)
                {
                    continue;
                }

                var result = await Users.DeleteAsync(user);

                Assert.True(
                    result.Succeeded,
                    string.Join(", ",
                        result.Errors.Select(
                            e => e.Description)));
            }
        }
        finally
        {
            Client.Dispose();
            _scope.Dispose();
            _factory.Dispose();
        }
    }

    private sealed class CsrfResponse
    {
        public string Token { get; set; } = string.Empty;
    }
}
