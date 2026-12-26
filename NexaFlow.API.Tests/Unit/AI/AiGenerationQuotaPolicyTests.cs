using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class AiGenerationQuotaPolicyTests
{
    [Theory]
    [InlineData(0, 0, 100, 500, true)]
    [InlineData(99, 499, 100, 500, true)]
    [InlineData(100, 499, 100, 500, false)]
    [InlineData(99, 500, 100, 500, false)]
    [InlineData(100, 500, 100, 500, false)]
    [InlineData(101, 501, 100, 500, false)]
    [InlineData(-1, 0, 100, 500, false)]
    [InlineData(0, -1, 100, 500, false)]
    [InlineData(0, 0, 0, 500, false)]
    [InlineData(0, 0, 100, 0, false)]
    public void QuotasRequireAvailableAccountAndWorkspaceCapacity(
        int accountUsage,
        int workspaceUsage,
        int accountLimit,
        int workspaceLimit,
        bool expected)
    {
        Assert.Equal(
            expected,
            AiGenerationQuotaPolicy.CanReserve(
                accountUsage,
                workspaceUsage,
                accountLimit,
                workspaceLimit));
    }

    [Fact]
    public void DailyQuotaUsesUtcMidnight()
    {
        var now = new DateTime(
            2026, 12, 16, 23, 59, 59,
            DateTimeKind.Utc);

        Assert.Equal(
            new DateTime(
                2026, 12, 16, 0, 0, 0,
                DateTimeKind.Utc),
            AiGenerationQuotaPolicy.GetDayStart(now));
    }
}
