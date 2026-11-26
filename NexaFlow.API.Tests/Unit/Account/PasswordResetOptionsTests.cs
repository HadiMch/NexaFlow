using NexaFlow.API.Options;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class PasswordResetOptionsTests
{
    [Fact]
    public void DefaultExpiration_IsFifteenMinutes()
    {
        var options = new AccountSecurityOptions();

        Assert.Equal(15, options.PasswordResetExpirationMinutes);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(10)]
    [InlineData(15)]
    [InlineData(30)]
    public void ValidExpiration_IsAccepted(int minutes)
    {
        var options = new AccountSecurityOptions
        {
            FrontendBaseUrl = "https://localhost:5173",
            PasswordResetExpirationMinutes = minutes
        };

        var validator = new AccountSecurityOptionsValidator();

        Assert.True(validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(31)]
    [InlineData(60)]
    [InlineData(int.MaxValue)]
    public void InvalidExpiration_IsRejected(int minutes)
    {
        var options = new AccountSecurityOptions
        {
            FrontendBaseUrl = "https://localhost:5173",
            PasswordResetExpirationMinutes = minutes
        };

        var validator = new AccountSecurityOptionsValidator();
        var result = validator.Validate(null, options);

        Assert.True(result.Failed);

        Assert.Contains(
            result.Failures!,
            failure => failure.Contains(
                "Password reset expiration",
                StringComparison.Ordinal));
    }
}
