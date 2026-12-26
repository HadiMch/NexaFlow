
using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Customers;

public class CustomerReadTests
{
    [Fact]
    public async Task GetCustomerById_ExistingCustomer_ReturnsOk()
    {
        await using var fixture = await CustomerWorkspaceFixture.CreateAsync();

        var customer = await fixture.CreateCustomerAsync();
        using var response = await fixture.Client.GetAsync($"/api/customers/{customer.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<Customer>();

        Assert.NotNull(result);
        Assert.Equal(customer.Id, result.Id);
        Assert.Equal(customer.Email, result.Email);
        Assert.Equal(fixture.WorkspaceId, result.WorkspaceId);
    }

    [Fact]
    public async Task GetCustomerById_NonExistingCustomer_ReturnsNotFound()
    {
        await using var fixture = await CustomerWorkspaceFixture.CreateAsync();

        using var response = await fixture.Client.GetAsync("/api/customers/2147483647");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task GetCustomers_InvalidPagination_ReturnsBadRequest(int page, int pageSize)
    {
        await using var fixture = await CustomerWorkspaceFixture.CreateAsync();
        using var response = await fixture.Client.GetAsync($"/api/customers?page={page}&pageSize={pageSize}");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}