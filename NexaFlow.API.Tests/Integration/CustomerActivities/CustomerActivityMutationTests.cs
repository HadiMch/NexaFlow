
using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs;
using NexaFlow.API.Models;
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

        using var response = await fixture.Client.PutAsJsonAsync(
            "/api/customeractivities/2147483647",
            dto);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Member_CannotDeleteOwnActivity()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync(
                WorkspaceRole.Member);

        var customer = await fixture.CreateCustomerAsync();

        var dto = new CreateCustomerActivityDto
        {
            CustomerId = customer.Id,
            Type = "Call",
            Description = "Activity protected from Member deletion",
            FollowUpDate = null
        };

        using var createResponse = await fixture.Client.PostAsJsonAsync(
            "/api/customeractivities",
            dto);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var activity = await createResponse.Content
            .ReadFromJsonAsync<CustomerActivityResponseDto>();

        Assert.NotNull(activity);

        using var deleteResponse = await fixture.Client.DeleteAsync(
            $"/api/customeractivities/{activity.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, deleteResponse.StatusCode);

        using var readResponse = await fixture.Client.GetAsync(
            $"/api/customeractivities/{activity.Id}");

        Assert.Equal(HttpStatusCode.OK, readResponse.StatusCode);
    }

    [Theory]
    [InlineData(WorkspaceRole.Admin)]
    [InlineData(WorkspaceRole.Owner)]
    public async Task PrivilegedUser_CanDeleteOwnActivity(
        WorkspaceRole role)
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync(role);

        var customer = await fixture.CreateCustomerAsync();

        var dto = new CreateCustomerActivityDto
        {
            CustomerId = customer.Id,
            Type = "Call",
            Description = "Privileged deletion test",
            FollowUpDate = null
        };

        using var createResponse = await fixture.Client.PostAsJsonAsync(
            "/api/customeractivities",
            dto);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var activity = await createResponse.Content
            .ReadFromJsonAsync<CustomerActivityResponseDto>();

        Assert.NotNull(activity);

        using var deleteResponse = await fixture.Client.DeleteAsync(
            $"/api/customeractivities/{activity.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        using var readResponse = await fixture.Client.GetAsync(
            $"/api/customeractivities/{activity.Id}");

        Assert.Equal(HttpStatusCode.NotFound, readResponse.StatusCode);
    }

    [Fact]
    public async Task Admin_DeleteNonExistingActivity_ReturnsNotFound()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync(
                WorkspaceRole.Admin);

        using var response = await fixture.Client.DeleteAsync(
            "/api/customeractivities/2147483647");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetActivity_NonExistingActivity_ReturnsNotFound()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        using var response = await fixture.Client.GetAsync(
            "/api/customeractivities/2147483647");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
