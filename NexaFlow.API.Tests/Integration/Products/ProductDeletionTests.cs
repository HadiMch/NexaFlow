
using System.Net;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Products;

public class ProductDeletionTests
{
    [Fact]
    public async Task Member_CannotDeleteOwnProduct()
    {
        await using var fixture =
            await ProductWorkspaceFixture.CreateAsync(
                WorkspaceRole.Member);

        var product = await fixture.CreateProductAsync();

        using var response = await fixture.Client.DeleteAsync(
            $"/api/products/{product.Id}");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);

        using var getResponse = await fixture.Client.GetAsync(
            $"/api/products/{product.Id}");

        Assert.Equal(
            HttpStatusCode.OK,
            getResponse.StatusCode);
    }

    [Theory]
    [InlineData(WorkspaceRole.Admin)]
    [InlineData(WorkspaceRole.Owner)]
    public async Task PrivilegedUser_CanDeleteOwnProduct(
        WorkspaceRole role)
    {
        await using var fixture =
            await ProductWorkspaceFixture.CreateAsync(role);

        var product = await fixture.CreateProductAsync();

        using var response = await fixture.Client.DeleteAsync(
            $"/api/products/{product.Id}");

        Assert.Equal(
            HttpStatusCode.NoContent,
            response.StatusCode);

        using var getResponse = await fixture.Client.GetAsync(
            $"/api/products/{product.Id}");

        Assert.Equal(
            HttpStatusCode.NotFound,
            getResponse.StatusCode);
    }

    [Fact]
    public async Task Admin_DeleteNonExistingProduct_ReturnsNotFound()
    {
        await using var fixture =
            await ProductWorkspaceFixture.CreateAsync(
                WorkspaceRole.Admin);

        using var response = await fixture.Client.DeleteAsync(
            "/api/products/2147483647");

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }
}
