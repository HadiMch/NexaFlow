
using System.Net;
using NexaFlow.API.Tests.Integration.Infrastructure;
using Xunit;

namespace NexaFlow.API.Tests.Integration.Security;

public class TestAuthenticationTests
{
    [Fact]
    public async Task TestAuthentication_Disabled_IgnoresIdentityHeader()
    {
        using var factory = new NexaFlowWebApplicationFactory();

        using var client = factory.CreateClient();

        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.UserIdHeader,
            "test-user-1");

        using var response = await client.GetAsync("/api/customers");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task TestAuthentication_Enabled_WithoutIdentity_ReturnsUnauthorized()
    {
        using var factory = new NexaFlowWebApplicationFactory(
            enableTestAuthentication: true);

        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/customers");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }


    [Fact]
    public async Task TestAuthentication_Enabled_WithIdentity_PassesAuthentication()
    {
        using var factory = new NexaFlowWebApplicationFactory(
            enableTestAuthentication: true);

        using var client = factory.CreateClient();

        client.DefaultRequestHeaders.Add(
            TestAuthenticationHandler.UserIdHeader,
            "test-user-1");

        using var response = await client.GetAsync("/api/customers");

        // Authentication succeeded, but workspace selection is required.
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }


    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task TestAuthentication_InvalidIdentity_ReturnsUnauthorized(
        string userId)
    {
        using var factory = new NexaFlowWebApplicationFactory(
            enableTestAuthentication: true);

        using var client = factory.CreateClient();

        client.DefaultRequestHeaders.TryAddWithoutValidation(
            TestAuthenticationHandler.UserIdHeader,
            userId);

        using var response = await client.GetAsync("/api/customers");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }
}
