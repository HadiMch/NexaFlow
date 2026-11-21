
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Products;

public sealed class ProductWorkspaceFixture : IAsyncDisposable
{
    private readonly NexaFlowWebApplicationFactory _factory;
    private readonly IServiceScope _scope;
    private readonly AppDbContext _db;

    public HttpClient Client { get; }
    public Guid WorkspaceId { get; }
    public string UserId { get; }

    private ProductWorkspaceFixture(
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

    public static async Task<ProductWorkspaceFixture> CreateAsync( WorkspaceRole role = WorkspaceRole.Member)
    {
        var factory = new NexaFlowWebApplicationFactory(true);
        var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());

        var userId = Guid.NewGuid().ToString("N");
        var workspace = new Workspace { Name = "Inventory Test Workspace" };

        var user = new ApplicationUser
        {
            Id = userId,
            UserName = $"inventory-test-{userId}",
            Email = $"{userId}@example.com",
            IsActive = true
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
            TestAuthenticationHandler.UserIdHeader, userId);

        client.DefaultRequestHeaders.Add(
            "X-Workspace-Id", workspace.Id.ToString());

        return new ProductWorkspaceFixture(
            factory, scope, db, client, workspace.Id, userId);
    }

    public async Task<Product> CreateProductAsync()
    {
        var product = new Product
        {
            WorkspaceId = WorkspaceId,
            Name = "Test Inventory Product",
            SKU = $"INV-{Guid.NewGuid():N}",
            Quantity = 10,
            Price = 25m
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        return product;
    }


    public async ValueTask DisposeAsync()
    {
        try
        {
            _db.ChangeTracker.Clear();

            await _db.Products
                .Where(p => p.WorkspaceId == WorkspaceId)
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