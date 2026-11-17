using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs;
using NexaFlow.API.Tests.Integration.Customers;

namespace NexaFlow.API.Tests.Integration.CustomerActivities;

public class CustomerActivityMutationTests
{
    [Fact]
    public async Task UpdateActivity_NonExistingActivity_ReturnsNotFound()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        var dto = new UpdateCustomerActivityDto
        {
            Type = "Call",
            Description = "Attempt to update a nonexistent activity",
            FollowUpDate = null
        };

        var response = await fixture.Client.PutAsJsonAsync(
            "/api/customeractivities/2147483647",
            dto);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task DeleteActivity_NonExistingActivity_ReturnsNotFound()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        var response = await fixture.Client.DeleteAsync(
            "/api/customeractivities/2147483647");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task GetActivity_NonExistingActivity_ReturnsNotFound()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        var response = await fixture.Client.GetAsync(
            "/api/customeractivities/2147483647");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }
}