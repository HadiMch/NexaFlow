using NexaFlow.API.Options;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceInvitationRetryDelayTests
{
    private static WorkspaceInvitationRetryDelayCalculator
        CreateCalculator()
    {
        return new WorkspaceInvitationRetryDelayCalculator(
            Microsoft.Extensions.Options.Options.Create(
                new WorkspaceInvitationDeliveryOptions()));
    }

    [Theory]
    [InlineData(1, 30)]
    [InlineData(2, 60)]
    [InlineData(3, 120)]
    [InlineData(4, 240)]
    [InlineData(5, 480)]
    [InlineData(6, 960)]
    [InlineData(7, 1800)]
    [InlineData(100, 1800)]
    [InlineData(int.MaxValue, 1800)]
    public void RetryDelay_IncreasesUntilMaximum(
        int attempt, int expectedSeconds)
    {
        Assert.Equal(
            TimeSpan.FromSeconds(expectedSeconds),
            CreateCalculator().Calculate(attempt));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void InvalidAttempt_IsRejected(int attempt)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CreateCalculator().Calculate(attempt));
    }

    [Fact]
    public void CustomConfiguration_IsRespected()
    {
        var calculator = new WorkspaceInvitationRetryDelayCalculator(
            Microsoft.Extensions.Options.Options.Create(
                new WorkspaceInvitationDeliveryOptions
                {
                    InitialRetryDelaySeconds = 10,
                    MaxRetryDelaySeconds = 25
                }));

        Assert.Equal(TimeSpan.FromSeconds(10), calculator.Calculate(1));
        Assert.Equal(TimeSpan.FromSeconds(20), calculator.Calculate(2));
        Assert.Equal(TimeSpan.FromSeconds(25), calculator.Calculate(3));
    }
}
