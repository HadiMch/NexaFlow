
using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Customers;

public class CustomerCrossWorkspaceTests
{
    [Fact]
    public async Task OtherWorkspace_CannotReadCustomer()
    {
        await using var owner = await CustomerWorkspaceFixture.CreateAsync();
        await using var outsider = await CustomerWorkspaceFixture.CreateAsync();
        var customer = await owner.CreateCustomerAsync();

        using var response = await outsider.Client.GetAsync($"/api/customers/{customer.Id}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task OtherWorkspace_CannotModifyCustomer()
    {
        await using var owner = await CustomerWorkspaceFixture.CreateAsync();
        await using var outsider =
        await CustomerWorkspaceFixture.CreateAsync(WorkspaceRole.Admin);

        var customer = await owner.CreateCustomerAsync();
        var update = new UpdateCustomerDto
        {
            Name = "Unauthorized Update",
            Email = "unauthorized@example.com",
            Phone = "76999999"
        };

        using var put = await outsider.Client.PutAsJsonAsync($"/api/customers/{customer.Id}", update);

        using var delete = await outsider.Client.DeleteAsync($"/api/customers/{customer.Id}");

        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);

        var original = await owner.Client.GetFromJsonAsync<Customer>($"/api/customers/{customer.Id}");

        Assert.NotNull(original);
        Assert.Equal(customer.Name, original.Name);
        Assert.Equal(customer.Email, original.Email);
    }

    [Fact]
    public async Task OtherWorkspace_CannotDiscoverCustomers()
    {
        await using var owner = await CustomerWorkspaceFixture.CreateAsync();
        await using var outsider = await CustomerWorkspaceFixture.CreateAsync();

        await owner.CreateCustomerAsync();
        var page = await outsider.Client.GetFromJsonAsync<PagedResultDto<Customer>>("/api/customers");
        var search = await outsider.Client.GetFromJsonAsync<List<Customer>>("/api/customers/search?name=Test");
        var count = await outsider.Client.GetFromJsonAsync<int>("/api/customers/count");

        Assert.NotNull(page);
        Assert.Empty(page.Items);
        Assert.Equal(0, page.TotalCount);
        Assert.NotNull(search);
        Assert.Empty(search);
        Assert.Equal(0, count);
    }
}