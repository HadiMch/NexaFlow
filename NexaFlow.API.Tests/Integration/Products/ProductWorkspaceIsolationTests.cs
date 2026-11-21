
using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Products;

public class ProductWorkspaceIsolationTests
{
    [Fact]
    public async Task Member_CanReadOwnProduct()
    {
        await using var owner =
            await ProductWorkspaceFixture.CreateAsync();

        var product = await owner.CreateProductAsync();

        var result = await owner.Client
            .GetFromJsonAsync<Product>(
                $"/api/products/{product.Id}");

        Assert.NotNull(result);
        Assert.Equal(owner.WorkspaceId, result.WorkspaceId);
    }

    [Fact]
    public async Task OtherWorkspace_CannotReadProduct()
    {
        await using var owner =
            await ProductWorkspaceFixture.CreateAsync();

        await using var outsider =
            await ProductWorkspaceFixture.CreateAsync();

        var product = await owner.CreateProductAsync();

        using var response = await outsider.Client.GetAsync(
            $"/api/products/{product.Id}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }

    [Fact]
    public async Task OtherWorkspace_AdminCannotDeleteProduct()
    {
        await using var owner =
            await ProductWorkspaceFixture.CreateAsync();

        await using var outsider =
            await ProductWorkspaceFixture.CreateAsync(
                WorkspaceRole.Admin);

        var product = await owner.CreateProductAsync();

        using var response = await outsider.Client.DeleteAsync(
            $"/api/products/{product.Id}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);

        using var ownerResponse = await owner.Client.GetAsync(
            $"/api/products/{product.Id}");

        Assert.Equal(
            HttpStatusCode.OK,
            ownerResponse.StatusCode);
    }
}
