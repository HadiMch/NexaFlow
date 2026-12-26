using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;
using NexaFlow.API.Services.AI;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.AI;

internal sealed class AiConversationFixture : IAsyncDisposable
{
    private readonly NexaFlowWebApplicationFactory factory;
    private readonly IServiceScope serviceScope;

    public AppDbContext Db { get; }

    public AiConversationScope Scope { get; }

    public TimeProvider Clock { get; } = TimeProvider.System;

    public AiConversationContentProtector ContentProtector { get; }

    public AiConversationTitleProtector TitleProtector { get; }

    public AiConversationMessageMapper Mapper { get; }

    public AiConversationOptions Settings { get; } = new()
    {
        Enabled = true
    };

    public IOptions<AiConversationOptions> Configuration =>
        Microsoft.Extensions.Options.Options.Create(Settings);

    private AiConversationFixture(
        NexaFlowWebApplicationFactory factory,
        IServiceScope serviceScope,
        AppDbContext db,
        AiConversationScope scope)
    {
        this.factory = factory;
        this.serviceScope = serviceScope;

        Db = db;
        Scope = scope;

        var provider = new EphemeralDataProtectionProvider();

        ContentProtector = new(provider);
        TitleProtector = new(provider);
        Mapper = new(ContentProtector);
    }

    public static async Task<AiConversationFixture> CreateAsync(
        bool enableHttp = false,
        bool? streamingEnabled = null,
        bool businessContextEnabled = false)
    {
        var factory = new NexaFlowWebApplicationFactory(
            enableTestAuthentication: true,
            enableAiConversations: enableHttp,
            enableAiStreaming: streamingEnabled,
            enableAiBusinessContext: businessContextEnabled);
        var serviceScope = factory.Services.CreateScope();

        var db = serviceScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());

        var userId = Guid.NewGuid().ToString("N");

        var user = new ApplicationUser
        {
            Id = userId,
            UserName = $"ai-test-{userId}",
            Email = $"{userId}@example.com",
            IsActive = true
        };

        var workspace = new Workspace
        {
            Name = "AI Integration Test Workspace"
        };

        db.Users.Add(user);
        db.Workspaces.Add(workspace);

        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            User = user,
            Workspace = workspace,
            Role = WorkspaceRole.Member
        });

        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        return new AiConversationFixture(
            factory,
            serviceScope,
            db,
            new AiConversationScope(userId, workspace.Id));
    }

    public AiConversationCreationService Creation =>
        new(Db, Clock, Configuration, TitleProtector);

    public AiConversationReadService Reader =>
        new(Db, Mapper, TitleProtector);

    public AiConversationManagementService Management =>
        new(Db, Clock, TitleProtector);

    public AiConversationGenerationClaimService Claims =>
        new(Db, Clock, Configuration);

    public AiConversationSnapshotService Snapshots =>
        new(Db, new AiConversationHistoryService(Db, Mapper));

    public AiConversationTurnWriter Writer =>
        new(Db, Clock, ContentProtector, Mapper,
            TitleProtector, Configuration);

    public AiConversationCompletedRequestService Completed =>
        new(Db, Mapper, TitleProtector);

    public IServiceScope CreateIndependentScope() =>
        factory.Services.CreateScope();

    public HttpClient CreateClient()
    {
        var client = factory.CreateClient();

        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.UserIdHeader,
            Scope.UserId);

        client.DefaultRequestHeaders.Add(
            "X-Workspace-Id",
            Scope.WorkspaceId.ToString());

        return client;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            Db.ChangeTracker.Clear();

            await Db.Set<AiGenerationUsage>()
                .Where(item =>
                    item.UserId == Scope.UserId ||
                    item.WorkspaceId == Scope.WorkspaceId)
                .ExecuteDeleteAsync();

            await Db.AiConversations
                .Where(item => item.WorkspaceId == Scope.WorkspaceId)
                .ExecuteDeleteAsync();

            await Db.WorkspaceMemberships
                .Where(item => item.WorkspaceId == Scope.WorkspaceId)
                .ExecuteDeleteAsync();

            await Db.Workspaces
                .Where(item => item.Id == Scope.WorkspaceId)
                .ExecuteDeleteAsync();

            await Db.Users
                .Where(item => item.Id == Scope.UserId)
                .ExecuteDeleteAsync();
        }
        finally
        {
            serviceScope.Dispose();
            factory.Dispose();
        }
    }
}
