
using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Customers;

public class CustomerWorkspaceIsolationTests
{
    [Fact]
    public async Task Member_CanReadOwnCustomer()
    {
        await using var fixture = await CustomerWorkspaceFixture.CreateAsync();
        var customer = await fixture.CreateCustomerAsync();

        using var response = await fixture.Client.GetAsync($"/api/customers/{customer.Id}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<Customer>();
        Assert.NotNull(result);
        Assert.Equal(fixture.WorkspaceId, result.WorkspaceId);
    }

    [Fact]
    public async Task Member_CannotSelectUnauthorizedWorkspace()
    {
        await using var fixture = await CustomerWorkspaceFixture.CreateAsync();

        fixture.Client.DefaultRequestHeaders.Remove("X-Workspace-Id");
        fixture.Client.DefaultRequestHeaders.Add("X-Workspace-Id", Guid.NewGuid().ToString());

        using var response = await fixture.Client.GetAsync("/api/customers");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}