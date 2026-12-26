
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Tasks;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Tasks;

public sealed class TaskWorkspaceFixture : IAsyncDisposable
{
    private readonly NexaFlowWebApplicationFactory _factory;
    private readonly IServiceScope _scope;
    private readonly AppDbContext _db;

    public HttpClient Client { get; }
    public Guid WorkspaceId { get; }
    public string UserId { get; }

    private TaskWorkspaceFixture(
        NexaFlowWebApplicationFactory factory,
        IServiceScope scope,
        AppDbContext db,
        HttpClient client,
        Guid workspaceId,
        string userId)
    {
        _factory = factory;
        _scope = scope;
        _db = db;
        Client = client;
        WorkspaceId = workspaceId;
        UserId = userId;
    }

    public static async Task<TaskWorkspaceFixture> CreateAsync(WorkspaceRole role = WorkspaceRole.Member)
    {
        var factory = new NexaFlowWebApplicationFactory(true);
        var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());

        var userId = Guid.NewGuid().ToString("N");

        var user = new ApplicationUser
        {
            Id = userId,
            UserName = $"task-test-{userId}",
            Email = $"{userId}@example.com",
            IsActive = true
        };

        var workspace = new Workspace
        {
            Name = $"Task Test {userId}"
        };

        db.Users.Add(user);
        db.Workspaces.Add(workspace);

        db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            User = user,
            Workspace = workspace,
            Role = role
        });

        await db.SaveChangesAsync();

        var client = factory.CreateClient();

        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.UserIdHeader,
            userId);

        client.DefaultRequestHeaders.Add(
            "X-Workspace-Id",
            workspace.Id.ToString());

        return new TaskWorkspaceFixture(
            factory,
            scope,
            db,
            client,
            workspace.Id,
            userId);
    }

    public async Task<BusinessTaskResponseDto> CreateTaskAsync()
    {
        var dto = new CreateBusinessTaskDto
        {
            Title = "Workspace Isolation Test Task",
            Description = "Task security integration test",
            Priority = "High",
            Status = "To Do"
        };

        using var response = await Client.PostAsJsonAsync(
            "/api/businesstasks",
            dto);

        response.EnsureSuccessStatusCode();

        return (await response.Content
            .ReadFromJsonAsync<BusinessTaskResponseDto>())!;
    }

    public async Task<BusinessTask> InsertTaskAsync(
        BusinessTask task)
    {
        // Test data always belongs to this fixture's workspace.
        task.WorkspaceId = WorkspaceId;

        _db.BusinessTasks.Add(task);
        await _db.SaveChangesAsync();

        return task;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            _db.ChangeTracker.Clear();

            await _db.BusinessTasks
                .Where(t => t.WorkspaceId == WorkspaceId)
                .ExecuteDeleteAsync();

            await _db.WorkspaceMemberships
                .Where(m => m.WorkspaceId == WorkspaceId &&
                            m.UserId == UserId)
                .ExecuteDeleteAsync();

            await _db.Workspaces
                .Where(w => w.Id == WorkspaceId)
                .ExecuteDeleteAsync();

            await _db.Users
                .Where(u => u.Id == UserId)
                .ExecuteDeleteAsync();
        }
        finally
        {
            Client.Dispose();
            _scope.Dispose();
            _factory.Dispose();
        }
    }
}
