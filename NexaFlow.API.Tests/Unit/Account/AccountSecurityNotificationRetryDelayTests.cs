using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountSecurityNotificationRetryDelayTests
{
    [Theory]
    [InlineData(1, 30)]
    [InlineData(2, 60)]
    [InlineData(3, 120)]
    [InlineData(4, 240)]
    [InlineData(5, 480)]
    [InlineData(6, 960)]
    [InlineData(7, 1800)]
    [InlineData(8, 1800)]
    [InlineData(int.MaxValue, 1800)]
    public void RetryDelay_IsExponentialAndCapped(
        int attemptCount, int expectedSeconds)
    {
        var calculator = CreateCalculator();

        Assert.Equal(
            TimeSpan.FromSeconds(expectedSeconds),
            calculator.Calculate(attemptCount));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void InvalidAttemptCount_IsRejected(int attempts)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => CreateCalculator().Calculate(attempts));
    }

    [Theory]
    [InlineData(1, 10)]
    [InlineData(2, 20)]
    [InlineData(3, 25)]
    [InlineData(10, 25)]
    public void CustomConfiguration_IsRespected(
        int attempts, int expectedSeconds)
    {
        var calculator = CreateCalculator(
            initial: 10,
            maximum: 25);

        Assert.Equal(
            TimeSpan.FromSeconds(expectedSeconds),
            calculator.Calculate(attempts));
    }

    [Fact]
    public void EqualInitialAndMaximum_UsesConstantDelay()
    {
        var calculator = CreateCalculator(
            initial: 30,
            maximum: 30);

        Assert.Equal(
            TimeSpan.FromSeconds(30),
            calculator.Calculate(int.MaxValue));
    }

    private static AccountSecurityNotificationRetryDelayCalculator
        CreateCalculator(
            int initial = 30,
            int maximum = 1800)
    {
        return new(
            Microsoft.Extensions.Options.Options.Create(
                new AccountSecurityNotificationOptions
                {
                    InitialRetryDelaySeconds = initial,
                    MaxRetryDelaySeconds = maximum
                }));
    }
}
