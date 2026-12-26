using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Search;

namespace NexaFlow.API.Tests.Integration.Customers;

public sealed class GlobalSearchSafeguardTests
{
    [Fact]
    public async Task Search_RejectsExcessivelyLongQuery()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        var query = new string('a', 101);

        using var response = await fixture.Client.GetAsync(
            $"/api/search?q={query}");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Search_RejectsMissingWorkspaceHeader()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        fixture.Client.DefaultRequestHeaders.Remove(
            "X-Workspace-Id");

        using var response = await fixture.Client.GetAsync(
            "/api/search?q=customer");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Search_LimitsResultsToThirtyUniqueRecords()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        for (var index = 0; index < 35; index++)
        {
            await fixture.CreateCustomerAsync();
        }

        var results = await fixture.Client
            .GetFromJsonAsync<List<GlobalSearchResultDto>>(
                "/api/search?q=Test%20Customer");

        Assert.NotNull(results);
        Assert.Equal(30, results.Count);

        Assert.Equal(
            results.Count,
            results.Select(x => (x.Category, x.Id))
                .Distinct()
                .Count());
    }

    [Fact]
    public async Task Search_DisallowsResponseCaching()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        using var response = await fixture.Client.GetAsync(
            "/api/search?q=customer");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
    }
}
