using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Search;

namespace NexaFlow.API.Tests.Integration.Customers;

public sealed class GlobalSearchHttpTests
{
    [Fact]
    public async Task Member_CanSearchExistingCustomer()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        var customer = await fixture.CreateCustomerAsync();

        var query = Uri.EscapeDataString(customer.Name);

        using var response = await fixture.Client.GetAsync(
            $"/api/search?q={query}");

        var body = await response.Content.ReadAsStringAsync();

        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"Search returned {response.StatusCode}: {body}");

        var results = await response.Content
            .ReadFromJsonAsync<List<GlobalSearchResultDto>>();

        Assert.NotNull(results);

        Assert.Contains(results, result =>
            result.Category == "Customers" &&
            result.Id == customer.Id);
    }

    [Fact]
    public async Task Member_CannotSearchUnauthorizedWorkspace()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        fixture.Client.DefaultRequestHeaders.Remove(
            "X-Workspace-Id");

        fixture.Client.DefaultRequestHeaders.Add(
            "X-Workspace-Id",
            Guid.NewGuid().ToString());

        using var response = await fixture.Client.GetAsync(
            "/api/search?q=customer");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }
}
