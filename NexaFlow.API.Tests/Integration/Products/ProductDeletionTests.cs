
using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;

namespace NexaFlow.API.Tests.Integration.Products;

public class ProductDeletionTests
{
    [Fact]
    public async Task DeleteProduct_ExistingProduct_ReturnsNoContent()
    {
        await using var fixture =
            await ProductWorkspaceFixture.CreateAsync();

        var product = await fixture.CreateProductAsync();

        using var response = await fixture.Client.DeleteAsync(
            $"/api/products/{product.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        using var getResponse = await fixture.Client.GetAsync(
            $"/api/products/{product.Id}");

        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task DeleteProduct_NonExistingProduct_ReturnsNotFound()
    {
        await using var fixture =
            await ProductWorkspaceFixture.CreateAsync();

        using var response = await fixture.Client.DeleteAsync(
            "/api/products/2147483647");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
