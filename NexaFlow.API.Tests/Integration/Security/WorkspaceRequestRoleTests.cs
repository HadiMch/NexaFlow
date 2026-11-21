
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Security;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.Security;

public sealed class WorkspaceRequestRoleTests
{
    [Theory]
    [InlineData(WorkspaceRole.Member, false)]
    [InlineData(WorkspaceRole.Admin, true)]
    [InlineData(WorkspaceRole.Owner, true)]
    public async Task AdminRequirement_EnforcesWorkspaceRole(
        WorkspaceRole actualRole,
        bool expectedAllowed)
    {
        using var factory = new NexaFlowWebApplicationFactory();
        using var scope = factory.Services.CreateScope();

        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<AppDbContext>();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());

        var userId = Guid.NewGuid().ToString("N");

        var user = new ApplicationUser
        {
            Id = userId,
            UserName = $"role-test-{userId}",
            NormalizedUserName = $"ROLE-TEST-{userId}",
            Email = $"{userId}@example.com",
            NormalizedEmail = $"{userId}@EXAMPLE.COM",
            IsActive = true
        };

        var workspace = new Workspace
        {
            Name = $"Role Test {userId}"
        };

        var membership = new WorkspaceMembership
        {
            User = user,
            Workspace = workspace,
            Role = actualRole
        };

        db.Users.Add(user);
        db.Workspaces.Add(workspace);
        db.WorkspaceMemberships.Add(membership);

        await db.SaveChangesAsync();

        var accessor = services
            .GetRequiredService<IHttpContextAccessor>();

        try
        {
            var identity = new ClaimsIdentity(
                new[]
                {
                    new Claim(
                        ClaimTypes.NameIdentifier,
                        userId)
                },
                "IntegrationTest");

            var httpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(identity)
            };

            httpContext.Request.Headers["X-Workspace-Id"] =
                workspace.Id.ToString();

            accessor.HttpContext = httpContext;

            var requestContext = services
                .GetRequiredService<WorkspaceRequestContext>();

            if (expectedAllowed)
            {
                var workspaceId =
                    await requestContext.GetRequiredWorkspaceIdAsync(
                        WorkspaceRole.Admin);

                Assert.Equal(workspace.Id, workspaceId);
            }
            else
            {
                var error = await Assert.ThrowsAsync<
                    BadHttpRequestException>(
                    () => requestContext.GetRequiredWorkspaceIdAsync(
                        WorkspaceRole.Admin));

                Assert.Equal(
                    StatusCodes.Status403Forbidden,
                    error.StatusCode);
            }
        }
        finally
        {
            accessor.HttpContext = null;
            db.ChangeTracker.Clear();

            await db.WorkspaceMemberships
                .Where(m =>
                    m.WorkspaceId == workspace.Id &&
                    m.UserId == userId)
                .ExecuteDeleteAsync();

            await db.Workspaces
                .Where(w => w.Id == workspace.Id)
                .ExecuteDeleteAsync();

            await db.Users
                .Where(u => u.Id == userId)
                .ExecuteDeleteAsync();
        }
    }


    [Fact]
    public async Task RoleChanges_ImmediatelyAffectWorkspaceAuthorization()
    {
        using var factory = new NexaFlowWebApplicationFactory();
        using var scope = factory.Services.CreateScope();

        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<AppDbContext>();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());

        var userId = Guid.NewGuid().ToString("N");

        var user = new ApplicationUser
        {
            Id = userId,
            UserName = $"role-change-{userId}",
            NormalizedUserName = $"ROLE-CHANGE-{userId}",
            Email = $"{userId}@example.com",
            NormalizedEmail = $"{userId}@EXAMPLE.COM",
            IsActive = true
        };

        var workspace = new Workspace
        {
            Name = $"Role Change Test {userId}"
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

        var accessor = services
            .GetRequiredService<IHttpContextAccessor>();

        try
        {
            // Keep the same authenticated identity throughout the test.
            var identity = new ClaimsIdentity(
                new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, userId)
                },
                "IntegrationTest");

            var context = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(identity)
            };

            context.Request.Headers["X-Workspace-Id"] =
                workspace.Id.ToString();

            accessor.HttpContext = context;

            var requestContext = services
                .GetRequiredService<WorkspaceRequestContext>();

            async Task AssertAdminDeniedAsync()
            {
                var exception = await Assert.ThrowsAsync<
                    BadHttpRequestException>(
                    () => requestContext.GetRequiredWorkspaceIdAsync(
                        WorkspaceRole.Admin));

                Assert.Equal(
                    StatusCodes.Status403Forbidden,
                    exception.StatusCode);
            }

            async Task AssertAdminAllowedAsync()
            {
                var id = await requestContext
                    .GetRequiredWorkspaceIdAsync(WorkspaceRole.Admin);

                Assert.Equal(workspace.Id, id);
            }

            async Task SetRoleAsync(WorkspaceRole role)
            {
                var updated = await db.WorkspaceMemberships
                    .Where(m =>
                        m.WorkspaceId == workspace.Id &&
                        m.UserId == userId)
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(m => m.Role, role));

                Assert.Equal(1, updated);

                // Ensure subsequent reads do not use tracked entity state.
                db.ChangeTracker.Clear();
            }

            // 1. Member cannot perform Admin operations.
            await AssertAdminDeniedAsync();

            // 2. Promotion grants access without a new login.
            await SetRoleAsync(WorkspaceRole.Admin);
            await AssertAdminAllowedAsync();

            // 3. Demotion removes access without a new login.
            await SetRoleAsync(WorkspaceRole.Member);
            await AssertAdminDeniedAsync();

            // 4. Owner permissions also satisfy Admin requirements.
            await SetRoleAsync(WorkspaceRole.Owner);
            await AssertAdminAllowedAsync();

            // 5. Membership revocation denies access.
            var deleted = await db.WorkspaceMemberships
                .Where(m =>
                    m.WorkspaceId == workspace.Id &&
                    m.UserId == userId)
                .ExecuteDeleteAsync();

            Assert.Equal(1, deleted);

            db.ChangeTracker.Clear();

            await AssertAdminDeniedAsync();

            // Revoked users must also lose basic Member access.
            var memberException = await Assert.ThrowsAsync<
                BadHttpRequestException>(
                () => requestContext.GetRequiredWorkspaceIdAsync(
                    WorkspaceRole.Member));

            Assert.Equal(
                StatusCodes.Status403Forbidden,
                memberException.StatusCode);
        }
        finally
        {
            accessor.HttpContext = null;
            db.ChangeTracker.Clear();

            await db.WorkspaceMemberships
                .Where(m =>
                    m.WorkspaceId == workspace.Id &&
                    m.UserId == userId)
                .ExecuteDeleteAsync();

            await db.Workspaces
                .Where(w => w.Id == workspace.Id)
                .ExecuteDeleteAsync();

            await db.Users
                .Where(u => u.Id == userId)
                .ExecuteDeleteAsync();
        }
    }

}
