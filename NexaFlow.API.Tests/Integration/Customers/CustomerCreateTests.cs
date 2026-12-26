
using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Customers;

public class CustomerCreateTests
{
    private static CreateCustomerDto ValidDto() => new()
    {
        Name = "Test Customer",
        Email = "customer@example.com",
        Phone = "76999999"
    };

    [Fact]
    public async Task CreateCustomer_ValidData_ReturnsCreated()
    {
        await using var fixture = await CustomerWorkspaceFixture.CreateAsync();

        var dto = ValidDto();

        using var response = await fixture.Client.PostAsJsonAsync("/api/customers", dto);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var customer = await response.Content.ReadFromJsonAsync<Customer>();

        Assert.NotNull(customer);
        Assert.True(customer.Id > 0);
        Assert.Equal(fixture.WorkspaceId, customer.WorkspaceId);
        Assert.Equal(dto.Name, customer.Name);
        Assert.Equal(dto.Email, customer.Email);
        Assert.Equal(dto.Phone, customer.Phone);
    }

    [Fact]
    public async Task CreateCustomer_InvalidEmail_ReturnsBadRequest()
    {
        await using var fixture = await CustomerWorkspaceFixture.CreateAsync();

        var dto = ValidDto();
        dto.Email = "invalid-email";

        using var response = await fixture.Client.PostAsJsonAsync("/api/customers", dto);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateCustomer_EmptyName_ReturnsBadRequest()
    {
        await using var fixture = await CustomerWorkspaceFixture.CreateAsync();

        var dto = ValidDto();
        dto.Name = "";

        using var response = await fixture.Client.PostAsJsonAsync("/api/customers", dto);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}