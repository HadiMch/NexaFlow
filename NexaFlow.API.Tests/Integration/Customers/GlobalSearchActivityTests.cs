using System.Net.Http.Json;
using NexaFlow.API.DTOs.Search;

namespace NexaFlow.API.Tests.Integration.Customers;

public sealed class GlobalSearchActivityTests
{
    [Fact]
    public async Task Search_MatchingMultipleActivitiesReturnsCustomerOnce()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        var customer = await fixture.CreateCustomerAsync();

        await fixture.CreateSearchActivityAsync(
            customer, "Accounting consultation");

        await fixture.CreateSearchActivityAsync(
            customer, "Accounting follow-up");

        var results = await fixture.Client
            .GetFromJsonAsync<List<GlobalSearchResultDto>>(
                "/api/search?q=accounting");

        Assert.NotNull(results);

        Assert.Single(results, x =>
            x.Category == "Customers" &&
            x.Id == customer.Id);
    }

    [Fact]
    public async Task Search_DoesNotExposeForeignCustomerActivities()
    {
        await using var first =
            await CustomerWorkspaceFixture.CreateAsync();

        await using var second =
            await CustomerWorkspaceFixture.CreateAsync();

        var customer = await second.CreateCustomerAsync();

        await second.CreateSearchActivityAsync(
            customer, "Confidential reconciliation");

        var results = await first.Client
            .GetFromJsonAsync<List<GlobalSearchResultDto>>(
                "/api/search?q=Confidential");

        Assert.NotNull(results);
        Assert.Empty(results);
    }
}
