
using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs;
using NexaFlow.API.DTOs.Analytics;
using NexaFlow.API.Tests.Integration.Products;
using NexaFlow.API.Tests.Integration.Tasks;

namespace NexaFlow.API.Tests.Integration.Analytics;

public class AnalyticsOverviewTests
{
    [Fact]
    public async Task Overview_ReturnsSuccessfulResponse()
    {
        await using var fixture = await TaskWorkspaceFixture.CreateAsync();

        using var response = await fixture.Client.GetAsync(
            "/api/analytics/overview");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var overview = await response.Content
            .ReadFromJsonAsync<AnalyticsOverviewDto>();

        Assert.NotNull(overview);
        Assert.True(overview.TotalCustomers >= 0);
        Assert.True(overview.TotalProducts >= 0);
        Assert.True(overview.TotalTasks >= 0);
    }

    [Fact]
    public async Task Overview_CalculatesCompletionRateCorrectly()
    {
        await using var fixture = await TaskWorkspaceFixture.CreateAsync();

        await fixture.CreateTaskAsync();

        var overview = await fixture.Client
            .GetFromJsonAsync<AnalyticsOverviewDto>(
                "/api/analytics/overview");

        Assert.NotNull(overview);

        var expectedRate = overview.TotalTasks == 0
            ? 0m
            : Math.Round(
                (decimal)overview.CompletedTasks /
                overview.TotalTasks * 100m,
                2);

        Assert.Equal(expectedRate, overview.TaskCompletionRate);
        Assert.Equal(1, overview.TotalTasks);
        Assert.Equal(0m, overview.TaskCompletionRate);
    }

    [Fact]
    public async Task Overview_CalculatesInventoryTotalsCorrectly()
    {
        await using var fixture = await ProductWorkspaceFixture.CreateAsync();

        var product = await fixture.CreateProductAsync();

        var overview = await fixture.Client
            .GetFromJsonAsync<AnalyticsOverviewDto>(
                "/api/analytics/overview");

        Assert.NotNull(overview);

        Assert.Equal(1, overview.TotalProducts);
        Assert.Equal((long)product.Quantity, overview.TotalStockQuantity);
        Assert.Equal(
            product.Price * product.Quantity,
            overview.TotalInventoryValue);
    }

    [Fact]
    public async Task Overview_NewProduct_IncreasesInventoryTotals()
    {
        await using var fixture = await ProductWorkspaceFixture.CreateAsync();

        var before = await fixture.Client
            .GetFromJsonAsync<AnalyticsOverviewDto>(
                "/api/analytics/overview");

        Assert.NotNull(before);

        var dto = new CreateProductDto
        {
            Name = "Analytics Test Product",
            SKU = $"ANALYTICS-{Guid.NewGuid():N}",
            Quantity = 4,
            Price = 25m
        };

        using var createResponse = await fixture.Client.PostAsJsonAsync(
            "/api/products", dto);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var after = await fixture.Client
            .GetFromJsonAsync<AnalyticsOverviewDto>(
                "/api/analytics/overview");

        Assert.NotNull(after);

        Assert.Equal(
            before.TotalProducts + 1,
            after.TotalProducts);

        Assert.Equal(
            before.TotalStockQuantity + 4,
            after.TotalStockQuantity);

        Assert.Equal(
            before.TotalInventoryValue + 100m,
            after.TotalInventoryValue);

        Assert.Equal(
            before.LowStockProducts + 1,
            after.LowStockProducts);
    }
}
