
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
}
