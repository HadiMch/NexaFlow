using NexaFlow.API.Options;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class PasswordResetCooldownOptionsTests
{
    [Fact]
    public void DefaultCooldown_IsTwoMinutes()
    {
        Assert.Equal(
            2,
            new AccountSecurityOptions()
                .PasswordResetCooldownMinutes);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    public void ValidCooldown_IsAccepted(int minutes)
    {
        var options = new AccountSecurityOptions
        {
            FrontendBaseUrl = "https://localhost:5173",
            PasswordResetCooldownMinutes = minutes
        };

        var validator = new AccountSecurityOptionsValidator();

        Assert.True(validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(60)]
    [InlineData(int.MaxValue)]
    public void InvalidCooldown_IsRejected(int minutes)
    {
        var options = new AccountSecurityOptions
        {
            FrontendBaseUrl = "https://localhost:5173",
            PasswordResetCooldownMinutes = minutes
        };

        var validator = new AccountSecurityOptionsValidator();
        var result = validator.Validate(null, options);

        Assert.True(result.Failed);

        Assert.Contains(
            result.Failures!,
            failure => failure.Contains(
                "Password reset cooldown",
                StringComparison.Ordinal));
    }
}
