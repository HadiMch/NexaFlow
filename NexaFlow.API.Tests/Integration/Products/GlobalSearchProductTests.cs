using System.Net.Http.Json;
using NexaFlow.API.DTOs.Search;

namespace NexaFlow.API.Tests.Integration.Products;

public sealed class GlobalSearchProductTests
{
    [Theory]
    [InlineData("inventory")]
    [InlineData("INVENTORY")]
    [InlineData("duct")]
    public async Task Search_MatchesProductName(string query)
    {
        await using var fixture =
            await ProductWorkspaceFixture.CreateAsync();

        var product = await fixture.CreateProductAsync();

        var results = await fixture.Client
            .GetFromJsonAsync<List<GlobalSearchResultDto>>(
                $"/api/search?q={Uri.EscapeDataString(query)}");

        Assert.NotNull(results);

        Assert.Single(results, x =>
            x.Category == "Inventory" &&
            x.Id == product.Id);
    }

    [Fact]
    public async Task Search_MatchesProductSku()
    {
        await using var fixture =
            await ProductWorkspaceFixture.CreateAsync();

        var product = await fixture.CreateProductAsync();

        var results = await fixture.Client
            .GetFromJsonAsync<List<GlobalSearchResultDto>>(
                $"/api/search?q={Uri.EscapeDataString(product.SKU)}");

        Assert.NotNull(results);

        Assert.Single(results, x =>
            x.Category == "Inventory" &&
            x.Id == product.Id);
    }

    [Fact]
    public async Task Search_IsolatesProductsByWorkspace()
    {
        await using var first =
            await ProductWorkspaceFixture.CreateAsync();

        await using var second =
            await ProductWorkspaceFixture.CreateAsync();

        var own = await first.CreateProductAsync();
        var foreign = await second.CreateProductAsync();

        var results = await first.Client
            .GetFromJsonAsync<List<GlobalSearchResultDto>>(
                "/api/search?q=Inventory");

        Assert.NotNull(results);

        Assert.Contains(results, x =>
            x.Category == "Inventory" &&
            x.Id == own.Id);

        Assert.DoesNotContain(results, x =>
            x.Category == "Inventory" &&
            x.Id == foreign.Id);
    }
}
