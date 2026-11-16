
using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Products;

public class ProductWorkspaceAuthorizationTests
{
    [Fact]
    public async Task OtherWorkspace_CannotUpdateProduct()
    {
        await using var owner =
            await ProductWorkspaceFixture.CreateAsync();

        await using var outsider =
            await ProductWorkspaceFixture.CreateAsync();

        var product = await owner.CreateProductAsync();

        var dto = new UpdateProductDto
        {
            Name = "Unauthorized Update",
            SKU = "UNAUTHORIZED-001",
            Quantity = 999,
            Price = 999m
        };

        using var response = await outsider.Client.PutAsJsonAsync(
            $"/api/products/{product.Id}", dto);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var unchanged = await owner.Client.GetFromJsonAsync<Product>(
            $"/api/products/{product.Id}");

        Assert.NotNull(unchanged);
        Assert.Equal(product.Name, unchanged.Name);
        Assert.Equal(product.SKU, unchanged.SKU);
        Assert.Equal(product.Quantity, unchanged.Quantity);
    }

    [Fact]
    public async Task OtherWorkspace_CannotDiscoverProductInList()
    {
        await using var owner =
            await ProductWorkspaceFixture.CreateAsync();

        await using var outsider =
            await ProductWorkspaceFixture.CreateAsync();

        var product = await owner.CreateProductAsync();

        var products = await outsider.Client
            .GetFromJsonAsync<List<Product>>("/api/products");

        Assert.NotNull(products);
        Assert.DoesNotContain(
            products,
            p => p.Id == product.Id);
    }

    [Fact]
    public async Task InventoryStatistics_AreWorkspaceScoped()
    {
        await using var owner =
            await ProductWorkspaceFixture.CreateAsync();

        await using var outsider =
            await ProductWorkspaceFixture.CreateAsync();

        await owner.CreateProductAsync();

        var ownerStats = await owner.Client
            .GetFromJsonAsync<InventoryStatsDto>("/api/products/stats");

        var outsiderStats = await outsider.Client
            .GetFromJsonAsync<InventoryStatsDto>("/api/products/stats");

        Assert.NotNull(ownerStats);
        Assert.NotNull(outsiderStats);

        Assert.Equal(1, ownerStats.TotalProducts);
        Assert.Equal(10, ownerStats.TotalStockQuantity);
        Assert.Equal(250m, ownerStats.TotalInventoryValue);

        Assert.Equal(0, outsiderStats.TotalProducts);
        Assert.Equal(0, outsiderStats.TotalStockQuantity);
        Assert.Equal(0m, outsiderStats.TotalInventoryValue);
    }
}
