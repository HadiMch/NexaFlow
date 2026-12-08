using NexaFlow.API.Services.Mfa;

namespace NexaFlow.API.Tests.Unit.Mfa;

public sealed class AccountMfaLockoutDurationTests
{
    [Fact]
    public void FutureLockout_ReturnsRemainingSeconds()
    {
        var now = DateTimeOffset.UtcNow;

        Assert.Equal(
            120,
            AccountMfaLockoutDuration.GetRemainingSeconds(
                now.AddSeconds(120), now));
    }

    [Fact]
    public void FractionalRemainingTime_RoundsUp()
    {
        var now = DateTimeOffset.UtcNow;

        Assert.Equal(
            2,
            AccountMfaLockoutDuration.GetRemainingSeconds(
                now.AddMilliseconds(1500), now));
    }

    [Fact]
    public void ExpiredLockout_ReturnsOneSecond()
    {
        var now = DateTimeOffset.UtcNow;

        Assert.Equal(
            1,
            AccountMfaLockoutDuration.GetRemainingSeconds(
                now.AddSeconds(-10), now));
    }

    [Fact]
    public void MissingExpiration_ReturnsDefaultLockout()
    {
        Assert.Equal(
            900,
            AccountMfaLockoutDuration.GetRemainingSeconds(
                null, DateTimeOffset.UtcNow));
    }
}
