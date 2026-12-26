using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs;

namespace NexaFlow.API.Tests.Integration.Customers;

public sealed class CustomerActivityCountTests
{
    [Fact]
    public async Task CustomerReads_ReturnAccurateActivityCounts()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        var first = await fixture.CreateCustomerAsync();
        var second = await fixture.CreateCustomerAsync();

        await fixture.CreateSearchActivityAsync(first, "First activity");
        await fixture.CreateSearchActivityAsync(first, "Second activity");

        using var response = await fixture.Client.GetAsync(
            "/api/customers?page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var page = await response.Content
            .ReadFromJsonAsync<PagedResultDto<CustomerResponseDto>>();

        Assert.NotNull(page);

        var firstResult = Assert.Single(
            page.Items, item => item.Id == first.Id);

        var secondResult = Assert.Single(
            page.Items, item => item.Id == second.Id);

        Assert.Equal(2, firstResult.ActivityCount);
        Assert.Equal(0, secondResult.ActivityCount);

        using var detail = await fixture.Client.GetAsync(
            $"/api/customers/{first.Id}");

        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);

        var customer = await detail.Content
            .ReadFromJsonAsync<CustomerResponseDto>();

        Assert.NotNull(customer);
        Assert.Equal(2, customer.ActivityCount);
    }

    [Fact]
    public async Task CustomerSearch_ReturnsActivityCounts()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        var customer = await fixture.CreateCustomerAsync();

        await fixture.CreateSearchActivityAsync(customer, "Test activity");

        var search = Uri.EscapeDataString(customer.Name);

        using var response = await fixture.Client.GetAsync(
            $"/api/customers/search?name={search}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var results = await response.Content
            .ReadFromJsonAsync<List<CustomerResponseDto>>();

        Assert.NotNull(results);

        var result = Assert.Single(
            results, item => item.Id == customer.Id);

        Assert.Equal(1, result.ActivityCount);
    }

    [Fact]
    public async Task CustomerCounts_ExcludeOtherWorkspaces()
    {
        await using var first =
            await CustomerWorkspaceFixture.CreateAsync();

        await using var second =
            await CustomerWorkspaceFixture.CreateAsync();

        var own = await first.CreateCustomerAsync();
        var foreign = await second.CreateCustomerAsync();

        await second.CreateSearchActivityAsync(foreign, "Private activity");

        using var response = await first.Client.GetAsync(
            "/api/customers?page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var page = await response.Content
            .ReadFromJsonAsync<PagedResultDto<CustomerResponseDto>>();

        Assert.NotNull(page);

        var result = Assert.Single(
            page.Items, item => item.Id == own.Id);

        Assert.Equal(0, result.ActivityCount);

        Assert.DoesNotContain(
            page.Items, item => item.Id == foreign.Id);
    }
}
