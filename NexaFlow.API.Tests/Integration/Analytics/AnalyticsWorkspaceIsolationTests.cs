
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Analytics;
using NexaFlow.API.Tests.Integration.Tasks;
using NexaFlow.API.Tests.Integration.Customers;
using NexaFlow.API.Tests.Integration.Products;

namespace NexaFlow.API.Tests.Integration.Analytics;

public class AnalyticsWorkspaceIsolationTests
{
    [Fact]
    public async Task Overview_ExcludesOtherWorkspaceTasks()
    {
        await using var owner =
            await TaskWorkspaceFixture.CreateAsync();

        await using var outsider =
            await TaskWorkspaceFixture.CreateAsync();

        await owner.CreateTaskAsync();

        var ownerOverview = await owner.Client
            .GetFromJsonAsync<AnalyticsOverviewDto>(
                "/api/analytics/overview");

        var outsiderOverview = await outsider.Client
            .GetFromJsonAsync<AnalyticsOverviewDto>(
                "/api/analytics/overview");

        Assert.NotNull(ownerOverview);
        Assert.NotNull(outsiderOverview);

        Assert.Equal(1, ownerOverview.TotalTasks);
        Assert.Equal(1, ownerOverview.TodoTasks);

        Assert.Equal(0, outsiderOverview.TotalTasks);
        Assert.Equal(0, outsiderOverview.TodoTasks);
    }

    [Fact]
    public async Task TaskTrends_ExcludeOtherWorkspaceTasks()
    {
        await using var owner =
            await TaskWorkspaceFixture.CreateAsync();

        await using var outsider =
            await TaskWorkspaceFixture.CreateAsync();

        await owner.CreateTaskAsync();

        var ownerTrends = await owner.Client
            .GetFromJsonAsync<List<TaskTrendDto>>(
                "/api/analytics/task-trends?days=7");

        var outsiderTrends = await outsider.Client
            .GetFromJsonAsync<List<TaskTrendDto>>(
                "/api/analytics/task-trends?days=7");

        Assert.NotNull(ownerTrends);
        Assert.NotNull(outsiderTrends);

        Assert.Equal(7, ownerTrends.Count);
        Assert.Equal(7, outsiderTrends.Count);

        Assert.Equal(
            1,
            ownerTrends.Sum(t => t.CreatedTasks));

        Assert.Equal(
            0,
            outsiderTrends.Sum(t => t.CreatedTasks));
    }


    [Fact]
    public async Task Overview_ExcludesOtherWorkspaceCustomers()
    {
        await using var owner =
            await CustomerWorkspaceFixture.CreateAsync();

        await using var outsider =
            await CustomerWorkspaceFixture.CreateAsync();

        await owner.CreateCustomerAsync();

        var ownerOverview = await owner.Client
            .GetFromJsonAsync<AnalyticsOverviewDto>(
                "/api/analytics/overview");

        var outsiderOverview = await outsider.Client
            .GetFromJsonAsync<AnalyticsOverviewDto>(
                "/api/analytics/overview");

        Assert.NotNull(ownerOverview);
        Assert.NotNull(outsiderOverview);

        Assert.Equal(1, ownerOverview.TotalCustomers);
        Assert.Equal(0, outsiderOverview.TotalCustomers);
    }

    [Fact]
    public async Task Overview_ExcludesOtherWorkspaceInventory()
    {
        await using var owner =
            await ProductWorkspaceFixture.CreateAsync();

        await using var outsider =
            await ProductWorkspaceFixture.CreateAsync();

        var product = await owner.CreateProductAsync();

        var ownerOverview = await owner.Client
            .GetFromJsonAsync<AnalyticsOverviewDto>(
                "/api/analytics/overview");

        var outsiderOverview = await outsider.Client
            .GetFromJsonAsync<AnalyticsOverviewDto>(
                "/api/analytics/overview");

        Assert.NotNull(ownerOverview);
        Assert.NotNull(outsiderOverview);

        Assert.Equal(1, ownerOverview.TotalProducts);
        Assert.Equal(
            (long)product.Quantity,
            ownerOverview.TotalStockQuantity);
        Assert.Equal(
            product.Price * product.Quantity,
            ownerOverview.TotalInventoryValue);

        Assert.Equal(0, outsiderOverview.TotalProducts);
        Assert.Equal(0L, outsiderOverview.TotalStockQuantity);
        Assert.Equal(0m, outsiderOverview.TotalInventoryValue);
    }
}
