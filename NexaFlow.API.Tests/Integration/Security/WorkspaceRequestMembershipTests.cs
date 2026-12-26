
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Security;
using NexaFlow.API.Tests.Integration.Infrastructure;
using Xunit;

namespace NexaFlow.API.Tests.Integration.Security;

public class WorkspaceRequestMembershipTests
{
    [Fact]

    public async Task ActiveMember_CanAccessOwnWorkspace()
    {
        await VerifyAccessAsync(Scenario.Authorized, expectedAllowed: true);
    }

    [Fact]
    public async Task Member_CannotAccessAnotherWorkspace()
    {
        await VerifyAccessAsync(Scenario.OtherWorkspace, expectedAllowed: false);
    }

    [Fact]
    public async Task InactiveUser_IsDenied()
    {
        await VerifyAccessAsync(Scenario.InactiveUser, expectedAllowed: false);
    }

    [Fact]
    public async Task RevokedMembership_IsDenied()
    {
        await VerifyAccessAsync(Scenario.RevokedMembership, expectedAllowed: false);
    }

    private enum Scenario
    {
        Authorized,
        OtherWorkspace,
        InactiveUser,
        RevokedMembership
    }

    private static async Task VerifyAccessAsync(Scenario scenario, bool expectedAllowed)
    {

        using var factory = new NexaFlowWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<AppDbContext>();

        // Ensure the dedicated test database is migrated.
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());

        var userId = Guid.NewGuid().ToString("N");
        var user = new ApplicationUser
        {
            Id = userId,
            UserName = $"request-test-{userId}",
            NormalizedUserName = $"REQUEST-TEST-{userId}",
            Email = $"{userId}@example.com",
            NormalizedEmail = $"{userId}@EXAMPLE.COM",
            IsActive = true
        };

        var workspace = new Workspace
        {
            Name = "Request Test Workspace"
        };

        var otherWorkspace = new Workspace
        {
            Name = "Other Request Workspace"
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
        var accessor = services.GetRequiredService<IHttpContextAccessor>();

        try
        {
            if (scenario == Scenario.InactiveUser)
            {
                user.IsActive = false;
                await db.SaveChangesAsync();
            }

            if (scenario == Scenario.RevokedMembership)
            {
                db.WorkspaceMemberships.Remove(membership);
                await db.SaveChangesAsync();
            }

            var selectedWorkspaceId = scenario == Scenario.OtherWorkspace ? otherWorkspace.Id : workspace.Id;
            var identity = new ClaimsIdentity(
                new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id)
                },
                "IntegrationTest");

            var httpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(identity)
            };

            httpContext.Request.Headers["X-Workspace-Id"] = selectedWorkspaceId.ToString();
            accessor.HttpContext = httpContext;

            var requestContext = services.GetRequiredService<WorkspaceRequestContext>();

            if (expectedAllowed)
            {
                var result = await requestContext.GetRequiredWorkspaceIdAsync();

                Assert.Equal(selectedWorkspaceId, result);
            }

            else
            {
                var exception = await Assert.ThrowsAsync<
                        BadHttpRequestException>(
                        () => requestContext.GetRequiredWorkspaceIdAsync());

                Assert.Equal(StatusCodes.Status403Forbidden, exception.StatusCode);
            }
        }
        finally
        {
            accessor.HttpContext = null;

            // Detach tracked entities to prevent
            // duplicate deletion or concurrency conflicts.
            db.ChangeTracker.Clear();

            // Remove only this test's membership.
            await db.WorkspaceMemberships.Where(m => m.UserId == userId).ExecuteDeleteAsync();

            // Remove only workspaces created by this test.
            await db.Workspaces.Where(w => w.Id == workspace.Id || w.Id == otherWorkspace.Id).ExecuteDeleteAsync();

            // Remove only this test's user.
            await db.Users.Where(u => u.Id == userId).ExecuteDeleteAsync();
        }
    }
}