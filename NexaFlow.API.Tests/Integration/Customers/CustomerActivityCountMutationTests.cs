using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Customers;

public sealed class CustomerActivityCountMutationTests
{
    [Fact]
    public async Task ActivityMutations_KeepCustomerCountAccurate()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync(
                WorkspaceRole.Admin);

        var customer = await fixture.CreateCustomerAsync();

        async Task<int> ReadCountAsync()
        {
            using var response = await fixture.Client.GetAsync(
                $"/api/customers/{customer.Id}");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var result = await response.Content
                .ReadFromJsonAsync<CustomerResponseDto>();

            Assert.NotNull(result);

            return result.ActivityCount;
        }

        Assert.Equal(0, await ReadCountAsync());

        using var created = await fixture.Client.PostAsJsonAsync(
            "/api/CustomerActivities",
            new
            {
                CustomerId = customer.Id,
                Type = "Note",
                Description = "Activity count regression"
            });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var activity = await created.Content
            .ReadFromJsonAsync<CustomerActivityResponseDto>();

        Assert.NotNull(activity);

        Assert.Equal(1, await ReadCountAsync());

        using var updated = await fixture.Client.PutAsJsonAsync(
            $"/api/CustomerActivities/{activity.Id}",
            new
            {
                Type = "Call",
                Description = "Updated activity"
            });

        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);

        Assert.Equal(1, await ReadCountAsync());

        using var deleted = await fixture.Client.DeleteAsync(
            $"/api/CustomerActivities/{activity.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        Assert.Equal(0, await ReadCountAsync());
    }
}
