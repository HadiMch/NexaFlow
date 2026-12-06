using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using NexaFlow.API.DTOs;
using NexaFlow.API.Services.Products;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceLifecycleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceLifecycleProductMutationTests
{
    [Theory]
    [InlineData("create")]
    [InlineData("update")]
    [InlineData("delete")]
    public async Task PendingWorkspace_BlocksProductMutation(
        string operation)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("lifecycle-product");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        var service = new ProductWriteService(fixture.Db);

        var product = await service.CreateAsync(
            workspace.Id,
            new CreateProductDto
            {
                Name = "Original Product",
                SKU = Guid.NewGuid().ToString("N"),
                Quantity = 10,
                Price = 25
            },
            CancellationToken.None);

        await MarkPendingAsync(
            fixture, workspace.Id, owner.Id);

        var error = await Assert.ThrowsAsync<BadHttpRequestException>(
            async () =>
            {
                switch (operation)
                {
                    case "create":
                        await service.CreateAsync(
                            workspace.Id,
                            new CreateProductDto
                            {
                                Name = "Blocked Product",
                                SKU = Guid.NewGuid().ToString("N"),
                                Quantity = 5,
                                Price = 10
                            },
                            CancellationToken.None);
                        break;

                    case "update":
                        await service.UpdateAsync(
                            workspace.Id,
                            product.Id,
                            new UpdateProductDto
                            {
                                Name = "Blocked Update",
                                SKU = product.SKU,
                                Quantity = 99,
                                Price = 99
                            },
                            CancellationToken.None);
                        break;

                    case "delete":
                        await service.DeleteAsync(
                            workspace.Id,
                            product.Id,
                            CancellationToken.None);
                        break;
                }
            });

        Assert.Equal(403, error.StatusCode);

        var stored = await fixture.Db.Products
            .AsNoTracking()
            .Where(item => item.WorkspaceId == workspace.Id)
            .SingleAsync();

        Assert.Equal(product.Id, stored.Id);
        Assert.Equal("Original Product", stored.Name);
        Assert.Equal(10, stored.Quantity);
        Assert.Equal(25m, stored.Price);
    }
}
