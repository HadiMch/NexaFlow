
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Security;
using NexaFlow.API.Tests.Integration.Infrastructure;
using Xunit;

namespace NexaFlow.API.Tests.Integration.Security;

public class WorkspaceAccessServiceTests
{
    [Fact]
    public async Task Member_CanAccessOwnWorkspace()
    {
        await WithWorkspaceAsync(async (service, data, _) =>
        {
            var allowed = await service.HasAccessAsync(
                Principal(data.User.Id),
                data.Workspace.Id);

            Assert.True(allowed);
        });
    }

    [Fact]
    public async Task Member_CannotAccessAnotherWorkspace()
    {
        await WithWorkspaceAsync(async (service, data, _) =>
        {
            var allowed = await service.HasAccessAsync(
                Principal(data.User.Id),
                data.OtherWorkspace.Id);

            Assert.False(allowed);
        });
    }

    [Fact]
    public async Task Member_CannotUseAdminPermissions()
    {
        await WithWorkspaceAsync(async (service, data, _) =>
        {
            var allowed = await service.HasAccessAsync(
                Principal(data.User.Id),
                data.Workspace.Id,
                WorkspaceRole.Admin);

            Assert.False(allowed);
        });
    }

    [Fact]
    public async Task InactiveUser_IsDenied()
    {
        await WithWorkspaceAsync(async (service, data, db) =>
        {
            data.User.IsActive = false;
            await db.SaveChangesAsync();

            var allowed = await service.HasAccessAsync(
                Principal(data.User.Id),
                data.Workspace.Id);

            Assert.False(allowed);
        });
    }

    [Fact]
    public async Task AnonymousUser_IsDenied()
    {
        await WithWorkspaceAsync(async (service, data, _) =>
        {
            var allowed = await service.HasAccessAsync(
                new ClaimsPrincipal(new ClaimsIdentity()),
                data.Workspace.Id);

            Assert.False(allowed);
        });
    }

    [Fact]
    public async Task EmptyWorkspaceId_IsDenied()
    {
        await WithWorkspaceAsync(async (service, data, _) =>
        {
            var allowed = await service.HasAccessAsync(
                Principal(data.User.Id),
                Guid.Empty);

            Assert.False(allowed);
        });
    }

    [Fact]
    public async Task UnknownUser_IsDenied()
    {
        await WithWorkspaceAsync(async (service, data, _) =>
        {
            var allowed = await service.HasAccessAsync(
                Principal(Guid.NewGuid().ToString("N")),
                data.Workspace.Id);

            Assert.False(allowed);
        });
    }

    private static ClaimsPrincipal Principal(string userId)
    {
        var identity = new ClaimsIdentity(
            new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId)
            },
            "IntegrationTest");

        return new ClaimsPrincipal(identity);
    }

    private static async Task WithWorkspaceAsync(
        Func<
            WorkspaceAccessService,
            TestData,
            AppDbContext,
            Task> assertion)
    {
        using var factory = new NexaFlowWebApplicationFactory();
        using var scope = factory.Services.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        // The dedicated test database must already be migrated.
        var pendingMigrations =
            await db.Database.GetPendingMigrationsAsync();

        Assert.Empty(pendingMigrations);

        var id = Guid.NewGuid().ToString("N");

        var user = new ApplicationUser
        {
            Id = id,
            UserName = $"workspace-test-{id}",
            NormalizedUserName = $"WORKSPACE-TEST-{id}",
            Email = $"{id}@example.com",
            NormalizedEmail = $"{id}@EXAMPLE.COM",
            IsActive = true
        };

        var workspace = new Workspace
        {
            Name = "Authorized Test Workspace"
        };

        var otherWorkspace = new Workspace
        {
            Name = "Unauthorized Test Workspace"
        };

        var membership = new WorkspaceMembership
        {
            User = user,
            Workspace = workspace,
            Role = WorkspaceRole.Member
        };

        db.Users.Add(user);
        db.Workspaces.AddRange(workspace, otherWorkspace);
        db.WorkspaceMemberships.Add(membership);

        await db.SaveChangesAsync();

        try
        {
            var service = scope.ServiceProvider
                .GetRequiredService<WorkspaceAccessService>();

            await assertion(
                service,
                new TestData(user, workspace, otherWorkspace),
                db);
        }
        finally
        {
            db.WorkspaceMemberships.Remove(membership);

            db.Workspaces.RemoveRange(
                workspace,
                otherWorkspace);

            db.Users.Remove(user);

            await db.SaveChangesAsync();
        }
    }

    private sealed record TestData(
        ApplicationUser User,
        Workspace Workspace,
        Workspace OtherWorkspace);
}
