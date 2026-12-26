using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Customers;
using NexaFlow.API.Tests.Integration.Infrastructure;

namespace NexaFlow.API.Tests.Integration.CustomerActivities;

public sealed class CustomerActivitySecurityBoundaryTests
{
    [Fact]
    public async Task LegacyCustomer_AllActivityOperationsAreDenied()
    {
        await using var owner = await CustomerWorkspaceFixture.CreateAsync(WorkspaceRole.Owner);

        using var factory = new NexaFlowWebApplicationFactory(true);
        using var scope = factory.Services.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var customer = new Customer
        {
            WorkspaceId = null,
            Name = "Legacy CRM Customer",
            Email = $"{Guid.NewGuid():N}@example.com",
            Phone = "76999999"
        };

        var activity = new CustomerActivity
        {
            Customer = customer,
            Type = "Call",
            Description = "Protected legacy activity",
            CreatedAt = DateTime.UtcNow
        };

        db.CustomerActivities.Add(activity);
        await db.SaveChangesAsync();

        try
        {
            using var get = await owner.Client.GetAsync(
                $"/api/customeractivities/{activity.Id}");

            Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);

            using var list = await owner.Client.GetAsync(
                $"/api/customeractivities/customer/{customer.Id}");

            Assert.Equal(HttpStatusCode.OK, list.StatusCode);

            var items = await list.Content
                .ReadFromJsonAsync<List<CustomerActivityResponseDto>>();

            Assert.NotNull(items);
            Assert.Empty(items);

            var createDto = new CreateCustomerActivityDto
            {
                CustomerId = customer.Id,
                Type = "Call",
                Description = "Unauthorized creation"
            };

            using var post = await owner.Client.PostAsJsonAsync(
                "/api/customeractivities",
                createDto);

            Assert.Equal(HttpStatusCode.NotFound, post.StatusCode);

            var updateDto = new UpdateCustomerActivityDto
            {
                Type = "Meeting",
                Description = "Unauthorized update"
            };

            using var put = await owner.Client.PutAsJsonAsync(
                $"/api/customeractivities/{activity.Id}",
                updateDto);

            Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);

            using var delete = await owner.Client.DeleteAsync(
                $"/api/customeractivities/{activity.Id}");

            Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);

            db.ChangeTracker.Clear();

            var unchanged = await db.CustomerActivities
                .AsNoTracking()
                .SingleAsync(a => a.Id == activity.Id);

            Assert.Equal("Call", unchanged.Type);
            Assert.Equal(
                "Protected legacy activity",
                unchanged.Description);

            Assert.Equal(
                1,
                await db.CustomerActivities.CountAsync(
                    a => a.CustomerId == customer.Id));
        }
        finally
        {
            db.ChangeTracker.Clear();

            // Customer deletion cascades to its activities.
            await db.Customers
                .Where(c => c.Id == customer.Id)
                .ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task MissingWorkspaceHeader_ReturnsBadRequest()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        fixture.Client.DefaultRequestHeaders.Remove("X-Workspace-Id");

        using var response = await fixture.Client.GetAsync(
            "/api/customeractivities/2147483647");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task AnonymousRequest_ReturnsUnauthorized()
    {
        using var factory = new NexaFlowWebApplicationFactory(
            enableTestAuthentication: false);

        using var client = factory.CreateClient();

        using var response = await client.GetAsync(
            "/api/customeractivities/2147483647");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }
}