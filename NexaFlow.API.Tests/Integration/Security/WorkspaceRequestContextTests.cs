
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Security;
using NexaFlow.API.Tests.Integration.Infrastructure;
using Xunit;

namespace NexaFlow.API.Tests.Integration.Security;

public class WorkspaceRequestContextTests
{
    [Fact]
    public async Task AnonymousUser_IsRejected()
    {
        await AssertRejectedAsync(
            Guid.NewGuid().ToString(),
            authenticated: false,
            StatusCodes.Status401Unauthorized);
    }

    [Fact]
    public async Task MissingWorkspaceHeader_IsRejected()
    {
        await AssertRejectedAsync(
            null,
            authenticated: true,
            StatusCodes.Status400BadRequest);
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid-workspace")]
    [InlineData("12345")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task InvalidWorkspaceHeader_IsRejected(string workspaceId)
    {
        await AssertRejectedAsync(
            workspaceId,
            authenticated: true,
            StatusCodes.Status400BadRequest);
    }

    private static async Task AssertRejectedAsync(string? workspaceId, bool authenticated, int expectedStatusCode)
    {
        using var factory = new NexaFlowWebApplicationFactory();

        using var scope = factory.Services.CreateScope();

        var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
        var requestContext = scope.ServiceProvider.GetRequiredService<WorkspaceRequestContext>();
        var httpContext = new DefaultHttpContext();

        if (authenticated)
        {
            var claims = new[]
            {
                new Claim(
                    ClaimTypes.NameIdentifier,
                    "test-user-1")
            };

            var identity = new ClaimsIdentity(claims, "TestAuthentication");

            httpContext.User = new ClaimsPrincipal(identity);
        }

        if (workspaceId is not null)
        {
            httpContext.Request.Headers["X-Workspace-Id"] = workspaceId;
        }

        accessor.HttpContext = httpContext;

        try
        {
            var exception = await Assert.ThrowsAsync<
                    BadHttpRequestException>(
                    () => requestContext.GetRequiredWorkspaceIdAsync());

            Assert.Equal(expectedStatusCode, exception.StatusCode);
        }
        finally
        {
            accessor.HttpContext = null;
        }
    }
}