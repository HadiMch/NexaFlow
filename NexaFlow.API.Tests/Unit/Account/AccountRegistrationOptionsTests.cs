using NexaFlow.API.Options;
using Xunit;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationOptionsTests
{
    private readonly AccountRegistrationOptionsValidator validator = new();

    [Fact]
    public void Registration_IsDisabledByDefault()
    {
        Assert.False(new AccountRegistrationOptions().Enabled);
    }

    [Fact]
    public void DefaultOptions_AreValid()
    {
        Assert.True(
            validator.Validate(null, new AccountRegistrationOptions())
                .Succeeded);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(9)]
    [InlineData(1441)]
    [InlineData(int.MaxValue)]
    public void InvalidExpiration_IsRejected(int minutes)
    {
        var options = new AccountRegistrationOptions
        {
            VerificationExpirationMinutes = minutes
        };

        Assert.True(validator.Validate(null, options).Failed);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(61)]
    [InlineData(int.MaxValue)]
    public void InvalidCooldown_IsRejected(int minutes)
    {
        var options = new AccountRegistrationOptions
        {
            ResendCooldownMinutes = minutes
        };

        Assert.True(validator.Validate(null, options).Failed);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(31)]
    public void CooldownNotShorterThanExpiration_IsRejected(int minutes)
    {
        var options = new AccountRegistrationOptions
        {
            VerificationExpirationMinutes = 30,
            ResendCooldownMinutes = minutes
        };

        Assert.True(validator.Validate(null, options).Failed);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(23)]
    [InlineData(721)]
    [InlineData(int.MaxValue)]
    public void InvalidRetention_IsRejected(int hours)
    {
        var options = new AccountRegistrationOptions
        {
            UnverifiedAccountRetentionHours = hours
        };

        Assert.True(validator.Validate(null, options).Failed);
    }

    [Fact]
    public void RetentionEqualToExpiration_IsRejected()
    {
        var options = new AccountRegistrationOptions
        {
            VerificationExpirationMinutes = 1440,
            UnverifiedAccountRetentionHours = 24
        };

        Assert.True(validator.Validate(null, options).Failed);
    }

    [Theory]
    [InlineData(10, 1, 24)]
    [InlineData(1440, 60, 25)]
    [InlineData(30, 5, 720)]
    public void ValidBoundaryOptions_AreAccepted(
        int expiration,
        int cooldown,
        int retention)
    {
        var options = new AccountRegistrationOptions
        {
            VerificationExpirationMinutes = expiration,
            ResendCooldownMinutes = cooldown,
            UnverifiedAccountRetentionHours = retention
        };

        Assert.True(validator.Validate(null, options).Succeeded);
    }
}
