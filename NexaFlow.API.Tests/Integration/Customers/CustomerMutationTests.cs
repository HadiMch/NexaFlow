
using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Customers;

public class CustomerMutationTests
{
    [Fact]
    public async Task UpdateCustomer_ExistingCustomer_ReturnsNoContent()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        var customer = await fixture.CreateCustomerAsync();

        var dto = new UpdateCustomerDto
        {
            Name = "Updated Customer",
            Email = "updated@example.com",
            Phone = "76999999"
        };

        using var response = await fixture.Client.PutAsJsonAsync(
            $"/api/customers/{customer.Id}", dto);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var updated = await fixture.Client
            .GetFromJsonAsync<Customer>(
                $"/api/customers/{customer.Id}");

        Assert.NotNull(updated);
        Assert.Equal(dto.Name, updated.Name);
        Assert.Equal(dto.Email, updated.Email);
    }

    [Fact]
    public async Task UpdateCustomer_NonExistingCustomer_ReturnsNotFound()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        var dto = new UpdateCustomerDto
        {
            Name = "Unknown Customer",
            Email = "unknown@example.com"
        };

        using var response = await fixture.Client.PutAsJsonAsync(
            "/api/customers/2147483647", dto);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Member_CannotDeleteOwnCustomer()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync(
                WorkspaceRole.Member);

        var customer = await fixture.CreateCustomerAsync();

        using var response = await fixture.Client.DeleteAsync(
            $"/api/customers/{customer.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        // The denied operation must not remove the customer.
        using var getResponse = await fixture.Client.GetAsync(
            $"/api/customers/{customer.Id}");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Theory]
    [InlineData(WorkspaceRole.Admin)]
    [InlineData(WorkspaceRole.Owner)]
    public async Task PrivilegedUser_CanDeleteOwnCustomer(
        WorkspaceRole role)
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync(role);

        var customer = await fixture.CreateCustomerAsync();

        using var response = await fixture.Client.DeleteAsync(
            $"/api/customers/{customer.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var getResponse = await fixture.Client.GetAsync(
            $"/api/customers/{customer.Id}");

        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task Admin_DeleteNonExistingCustomer_ReturnsNotFound()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync(
                WorkspaceRole.Admin);

        using var response = await fixture.Client.DeleteAsync(
            "/api/customers/2147483647");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
