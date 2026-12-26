using System.Net;
using NexaFlow.API.Extensions;

namespace NexaFlow.API.Tests.Integration.Customers;

public sealed class GlobalSearchRateLimitTests
{
    [Fact]
    public async Task Search_LimitsRequestsPerAuthenticatedUser()
    {
        await using var first =
            await CustomerWorkspaceFixture.CreateAsync();

        await using var second =
            await CustomerWorkspaceFixture.CreateAsync();

        using var secondClient = first.CreateIndependentClient(
            second.UserId,
            second.WorkspaceId);

        using var baseline = await secondClient.GetAsync(
            "/api/search?q=");

        Assert.Equal(HttpStatusCode.OK, baseline.StatusCode);

        for (var index = 0;
             index < GlobalSearchRateLimitingExtensions.PermitLimit;
             index++)
        {
            using var response = await first.Client.GetAsync(
                "/api/search?q=");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        using var rejected = await first.Client.GetAsync(
            "/api/search?q=");

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            rejected.StatusCode);

        using var independent = await secondClient.GetAsync(
            "/api/search?q=");

        Assert.Equal(
            HttpStatusCode.OK,
            independent.StatusCode);

        using var stillRejected = await first.Client.GetAsync(
            "/api/search?q=");

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            stillRejected.StatusCode);
    }
}
