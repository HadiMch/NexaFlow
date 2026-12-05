using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationDeliveryRetryDelayTests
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
    public void RetryDelay_IsExponentialAndBounded(
        int attempts,
        int expectedSeconds)
    {
        var options = new AccountRegistrationDeliveryOptions();

        var result =
            AccountRegistrationDeliveryRetryDelay.Calculate(
                attempts, options);

        Assert.Equal(
            TimeSpan.FromSeconds(expectedSeconds),
            result);
    }

    [Fact]
    public void CustomOptions_AreRespected()
    {
        var options = new AccountRegistrationDeliveryOptions
        {
            InitialRetryDelaySeconds = 10,
            MaxRetryDelaySeconds = 25
        };

        Assert.Equal(
            TimeSpan.FromSeconds(10),
            AccountRegistrationDeliveryRetryDelay.Calculate(
                1, options));

        Assert.Equal(
            TimeSpan.FromSeconds(20),
            AccountRegistrationDeliveryRetryDelay.Calculate(
                2, options));

        Assert.Equal(
            TimeSpan.FromSeconds(25),
            AccountRegistrationDeliveryRetryDelay.Calculate(
                3, options));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void InvalidAttempts_AreRejected(int attempts)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AccountRegistrationDeliveryRetryDelay.Calculate(
                attempts,
                new AccountRegistrationDeliveryOptions()));
    }

    [Theory]
    [InlineData(0, 1800)]
    [InlineData(-1, 1800)]
    [InlineData(30, 20)]
    [InlineData(30, 0)]
    public void InvalidConfiguration_IsRejected(
        int initial,
        int maximum)
    {
        var options = new AccountRegistrationDeliveryOptions
        {
            InitialRetryDelaySeconds = initial,
            MaxRetryDelaySeconds = maximum
        };

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AccountRegistrationDeliveryRetryDelay.Calculate(
                1, options));
    }

    [Fact]
    public void NullOptions_AreRejected()
    {
        Assert.Throws<ArgumentNullException>(() =>
            AccountRegistrationDeliveryRetryDelay.Calculate(
                1, null!));
    }

    [Fact]
    public void LargeConfiguration_DoesNotOverflow()
    {
        var options = new AccountRegistrationDeliveryOptions
        {
            InitialRetryDelaySeconds = int.MaxValue - 1,
            MaxRetryDelaySeconds = int.MaxValue
        };

        Assert.Equal(
            TimeSpan.FromSeconds(int.MaxValue),
            AccountRegistrationDeliveryRetryDelay.Calculate(
                2, options));
    }
}
