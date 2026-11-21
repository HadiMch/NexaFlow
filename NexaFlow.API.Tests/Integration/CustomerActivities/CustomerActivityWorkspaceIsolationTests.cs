using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs;
using NexaFlow.API.Tests.Integration.Customers;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.CustomerActivities;

public sealed class CustomerActivityWorkspaceIsolationTests
{
    private static CreateCustomerActivityDto CreateDto(int customerId)
    {
        return new CreateCustomerActivityDto
        {
            CustomerId = customerId,
            Type = "Call",
            Description = "Original activity",
            FollowUpDate = null
        };
    }

    private static UpdateCustomerActivityDto UpdateDto()
    {
        return new UpdateCustomerActivityDto
        {
            Type = "Meeting",
            Description = "Unauthorized modification",
            FollowUpDate = null
        };
    }

    private static async Task<CustomerActivityResponseDto> CreateActivityAsync(
        CustomerWorkspaceFixture fixture,
        int customerId)
    {
        using var response = await fixture.Client.PostAsJsonAsync(
            "/api/customeractivities",
            CreateDto(customerId));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var activity = await response.Content
            .ReadFromJsonAsync<CustomerActivityResponseDto>();

        Assert.NotNull(activity);

        return activity;
    }

    [Fact]
    public async Task Owner_CanPerformActivityLifecycle()
    {
        await using var owner =
            await CustomerWorkspaceFixture.CreateAsync(WorkspaceRole.Owner);

        var customer = await owner.CreateCustomerAsync();

        var activity = await CreateActivityAsync(owner, customer.Id);

        using var get = await owner.Client.GetAsync(
            $"/api/customeractivities/{activity.Id}");

        Assert.Equal(HttpStatusCode.OK, get.StatusCode);

        var retrieved = await get.Content
            .ReadFromJsonAsync<CustomerActivityResponseDto>();

        Assert.NotNull(retrieved);
        Assert.Equal(customer.Id, retrieved.CustomerId);

        var activities = await owner.Client
            .GetFromJsonAsync<List<CustomerActivityResponseDto>>(
                $"/api/customeractivities/customer/{customer.Id}");

        Assert.NotNull(activities);
        Assert.Contains(activities, a => a.Id == activity.Id);

        var update = new UpdateCustomerActivityDto
        {
            Type = "Meeting",
            Description = "Authorized update",
            FollowUpDate = null
        };

        using var put = await owner.Client.PutAsJsonAsync(
            $"/api/customeractivities/{activity.Id}",
            update);

        Assert.Equal(HttpStatusCode.NoContent, put.StatusCode);

        var updated = await owner.Client
            .GetFromJsonAsync<CustomerActivityResponseDto>(
                $"/api/customeractivities/{activity.Id}");

        Assert.NotNull(updated);
        Assert.Equal("Meeting", updated.Type);
        Assert.Equal("Authorized update", updated.Description);

        using var delete = await owner.Client.DeleteAsync(
            $"/api/customeractivities/{activity.Id}");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        using var missing = await owner.Client.GetAsync(
            $"/api/customeractivities/{activity.Id}");

        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task OtherWorkspace_CannotReadOrDiscoverActivities()
    {
        await using var owner =
            await CustomerWorkspaceFixture.CreateAsync();

        await using var outsider =
            await CustomerWorkspaceFixture.CreateAsync();

        var customer = await owner.CreateCustomerAsync();
        var activity = await CreateActivityAsync(owner, customer.Id);

        using var get = await outsider.Client.GetAsync(
            $"/api/customeractivities/{activity.Id}");

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);

        using var list = await outsider.Client.GetAsync(
            $"/api/customeractivities/customer/{customer.Id}");

        Assert.Equal(HttpStatusCode.OK, list.StatusCode);

        var activities = await list.Content
            .ReadFromJsonAsync<List<CustomerActivityResponseDto>>();

        Assert.NotNull(activities);
        Assert.Empty(activities);
    }

    [Fact]
    public async Task OtherWorkspace_CannotCreateActivityForForeignCustomer()
    {
        await using var owner =
            await CustomerWorkspaceFixture.CreateAsync();

        await using var outsider =
            await CustomerWorkspaceFixture.CreateAsync();

        var customer = await owner.CreateCustomerAsync();

        using var response = await outsider.Client.PostAsJsonAsync(
            "/api/customeractivities",
            CreateDto(customer.Id));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var activities = await owner.Client
            .GetFromJsonAsync<List<CustomerActivityResponseDto>>(
                $"/api/customeractivities/customer/{customer.Id}");

        Assert.NotNull(activities);
        Assert.Empty(activities);
    }

    [Fact]
    public async Task OtherWorkspace_CannotUpdateActivity()
    {
        await using var owner =
            await CustomerWorkspaceFixture.CreateAsync();

        await using var outsider =
            await CustomerWorkspaceFixture.CreateAsync();

        var customer = await owner.CreateCustomerAsync();
        var activity = await CreateActivityAsync(owner, customer.Id);

        using var response = await outsider.Client.PutAsJsonAsync(
            $"/api/customeractivities/{activity.Id}",
            UpdateDto());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var original = await owner.Client
            .GetFromJsonAsync<CustomerActivityResponseDto>(
                $"/api/customeractivities/{activity.Id}");

        Assert.NotNull(original);
        Assert.Equal("Call", original.Type);
        Assert.Equal("Original activity", original.Description);
    }

    [Fact]
    public async Task OtherWorkspace_CannotDeleteActivity()
    {
        await using var owner =
            await CustomerWorkspaceFixture.CreateAsync();

        await using var outsider =
            await CustomerWorkspaceFixture.CreateAsync(WorkspaceRole.Admin);

        var customer = await owner.CreateCustomerAsync();
        var activity = await CreateActivityAsync(owner, customer.Id);

        using var response = await outsider.Client.DeleteAsync(
            $"/api/customeractivities/{activity.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        using var stillExists = await owner.Client.GetAsync(
            $"/api/customeractivities/{activity.Id}");

        Assert.Equal(HttpStatusCode.OK, stillExists.StatusCode);
    }

    [Fact]
    public async Task NonMember_CannotSelectAnotherWorkspace()
    {
        await using var owner =
            await CustomerWorkspaceFixture.CreateAsync();

        await using var outsider =
            await CustomerWorkspaceFixture.CreateAsync();

        var customer = await owner.CreateCustomerAsync();
        var activity = await CreateActivityAsync(owner, customer.Id);

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/customeractivities/{activity.Id}");

        request.Headers.Add(
            "X-Workspace-Id",
            owner.WorkspaceId.ToString());

        using var response = await outsider.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}