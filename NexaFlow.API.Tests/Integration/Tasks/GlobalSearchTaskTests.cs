using System.Net.Http.Json;
using NexaFlow.API.DTOs.Search;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Tasks;

public sealed class GlobalSearchTaskTests
{
    [Theory]
    [InlineData("account")]
    [InlineData("ACCOUNT")]
    [InlineData("monthly")]
    [InlineData("high")]
    [InlineData("to do")]
    public async Task Search_MatchesTaskFields(string query)
    {
        await using var fixture =
            await TaskWorkspaceFixture.CreateAsync();

        var task = await fixture.InsertTaskAsync(
            new BusinessTask
            {
                Title = "Review account balances",
                Description = "Monthly account reconciliation",
                Priority = "High",
                Status = "To Do"
            });

        var results = await fixture.Client
            .GetFromJsonAsync<List<GlobalSearchResultDto>>(
                $"/api/search?q={Uri.EscapeDataString(query)}");

        Assert.NotNull(results);

        Assert.Single(results, x =>
            x.Category == "Tasks" &&
            x.Id == task.Id);
    }

    [Fact]
    public async Task Search_IsolatesTasksByWorkspace()
    {
        await using var first =
            await TaskWorkspaceFixture.CreateAsync();

        await using var second =
            await TaskWorkspaceFixture.CreateAsync();

        var own = await first.InsertTaskAsync(
            new BusinessTask
            {
                Title = "Monthly accounting"
            });

        var foreign = await second.InsertTaskAsync(
            new BusinessTask
            {
                Title = "Monthly accounting"
            });

        var results = await first.Client
            .GetFromJsonAsync<List<GlobalSearchResultDto>>(
                "/api/search?q=account");

        Assert.NotNull(results);

        Assert.Contains(results, x =>
            x.Category == "Tasks" &&
            x.Id == own.Id);

        Assert.DoesNotContain(results, x =>
            x.Category == "Tasks" &&
            x.Id == foreign.Id);
    }
}
