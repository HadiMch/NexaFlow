using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Search;

namespace NexaFlow.API.Tests.Integration.Customers;

public sealed class GlobalSearchMatchingHttpTests
{
    [Theory]
    [InlineData("Test Customer")]
    [InlineData("test")]
    [InlineData("TEST")]
    [InlineData("cust")]
    [InlineData("st Cust")]
    [InlineData("76999999")]
    [InlineData("example.com")]
    public async Task Search_MatchesCustomerFields(string query)
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        var customer = await fixture.CreateCustomerAsync();

        using var response = await fixture.Client.GetAsync(
            $"/api/search?q={Uri.EscapeDataString(query)}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var results = await response.Content
            .ReadFromJsonAsync<List<GlobalSearchResultDto>>();

        Assert.NotNull(results);

        Assert.Single(results, result =>
            result.Category == "Customers" &&
            result.Id == customer.Id);
    }

    [Fact]
    public async Task Search_PreservesDistinctCustomersWithSameName()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        var first = await fixture.CreateCustomerAsync();
        var second = await fixture.CreateCustomerAsync();

        var results = await fixture.Client
            .GetFromJsonAsync<List<GlobalSearchResultDto>>(
                "/api/search?q=Test%20Customer");

        Assert.NotNull(results);

        Assert.Single(results, result =>
            result.Category == "Customers" &&
            result.Id == first.Id);

        Assert.Single(results, result =>
            result.Category == "Customers" &&
            result.Id == second.Id);
    }

    [Fact]
    public async Task Search_DoesNotExposeAnotherWorkspace()
    {
        await using var first =
            await CustomerWorkspaceFixture.CreateAsync();

        await using var second =
            await CustomerWorkspaceFixture.CreateAsync();

        var own = await first.CreateCustomerAsync();
        var foreign = await second.CreateCustomerAsync();

        var results = await first.Client
            .GetFromJsonAsync<List<GlobalSearchResultDto>>(
                "/api/search?q=Test%20Customer");

        Assert.NotNull(results);

        Assert.Contains(results, result =>
            result.Category == "Customers" &&
            result.Id == own.Id);

        Assert.DoesNotContain(results, result =>
            result.Category == "Customers" &&
            result.Id == foreign.Id);
    }

    [Theory]
    [InlineData("%")]
    [InlineData("_")]
    [InlineData("\\")]
    [InlineData("unmatched-search-987654321")]
    public async Task Search_ReturnsEmptyForUnmatchedLiteral(string query)
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        await fixture.CreateCustomerAsync();

        var results = await fixture.Client
            .GetFromJsonAsync<List<GlobalSearchResultDto>>(
                $"/api/search?q={Uri.EscapeDataString(query)}");

        Assert.NotNull(results);
        Assert.Empty(results);
    }

    [Fact]
    public async Task Search_ExactTitleReceivesHighestScore()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        var customer = await fixture.CreateCustomerAsync();

        var results = await fixture.Client
            .GetFromJsonAsync<List<GlobalSearchResultDto>>(
                "/api/search?q=Test%20Customer");

        Assert.NotNull(results);

        var match = Assert.Single(results, result =>
            result.Category == "Customers" &&
            result.Id == customer.Id);

        Assert.Equal(100, match.Score);
    }

    [Fact]
    public async Task Search_EmptyQueryReturnsEmptyResults()
    {
        await using var fixture =
            await CustomerWorkspaceFixture.CreateAsync();

        await fixture.CreateCustomerAsync();

        var results = await fixture.Client
            .GetFromJsonAsync<List<GlobalSearchResultDto>>(
                "/api/search?q=");

        Assert.NotNull(results);
        Assert.Empty(results);
    }
}
