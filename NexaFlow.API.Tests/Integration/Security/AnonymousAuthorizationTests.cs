
using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.Tests.Integration.Infrastructure;
using Xunit;

namespace NexaFlow.API.Tests.Integration.Security;

public class AnonymousAuthorizationTests
{
    [Theory]
    [InlineData("/api/customers")]
    [InlineData("/api/products")]
    [InlineData("/api/businesstasks")]
    [InlineData("/api/analytics/overview")]
    [InlineData("/api/customeractivities/customer/1")]
    public async Task BusinessEndpoints_AnonymousGet_ReturnsUnauthorized(
        string endpoint)
    {
        using var factory = new NexaFlowWebApplicationFactory();

        using var client = factory.CreateClient();

        using var response = await client.GetAsync(endpoint);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task AiAssistant_AnonymousPost_ReturnsUnauthorized()
    {
        using var factory = new NexaFlowWebApplicationFactory();

        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/api/ai-assistant/chat",
            new
            {
                Message = "Hello"
            });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }
}
