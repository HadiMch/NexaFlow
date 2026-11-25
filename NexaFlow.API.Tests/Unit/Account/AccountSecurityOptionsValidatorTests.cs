using NexaFlow.API.Options;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountSecurityOptionsValidatorTests
{
    private readonly AccountSecurityOptionsValidator validator =
        new();

    [Theory]
    [InlineData("https://localhost:5173")]
    [InlineData("https://localhost:5173/")]
    [InlineData("https://app.example.com")]
    [InlineData("https://app.example.com/")]
    public void ValidHttpsOrigin_IsAccepted(string url)
    {
        var options = CreateValidOptions();

        options.FrontendBaseUrl = url;

        var result = validator.Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("http://localhost:5173")]
    [InlineData("http://app.example.com")]
    [InlineData("ftp://app.example.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("//app.example.com")]
    [InlineData("app.example.com")]
    [InlineData("https://user:password@app.example.com")]
    [InlineData("https://app.example.com?redirect=evil")]
    [InlineData("https://app.example.com#fragment")]
    [InlineData("https://app.example.com/account")]
    [InlineData("https://app.example.com\r\n")]
    [InlineData(" https://app.example.com")]
    [InlineData("https://app.example.com ")]
    public void InvalidFrontendUrl_IsRejected(string? url)
    {
        var options = CreateValidOptions();

        options.FrontendBaseUrl = url!;

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void OversizedFrontendUrl_IsRejected()
    {
        var options = CreateValidOptions();

        options.FrontendBaseUrl =
            "https://" + new string('a', 2048) + ".com";

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(15)]
    [InlineData(30)]
    [InlineData(60)]
    public void ValidExpiration_IsAccepted(int minutes)
    {
        var options = CreateValidOptions();

        options.EmailChangeExpirationMinutes = minutes;

        var result = validator.Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(61)]
    [InlineData(1440)]
    public void InvalidExpiration_IsRejected(int minutes)
    {
        var options = CreateValidOptions();

        options.EmailChangeExpirationMinutes = minutes;

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void DefaultExpiration_IsThirtyMinutes()
    {
        var options = new AccountSecurityOptions();

        Assert.Equal(
            30,
            options.EmailChangeExpirationMinutes);
    }

    [Fact]
    public void ValidationErrors_DoNotExposeConfigurationValues()
    {
        var options = CreateValidOptions();

        options.FrontendBaseUrl =
            "https://private-user:private-password@example.com";

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);

        Assert.DoesNotContain(
            "private-user",
            result.FailureMessage!);

        Assert.DoesNotContain(
            "private-password",
            result.FailureMessage!);
    }

    private static AccountSecurityOptions CreateValidOptions()
    {
        return new AccountSecurityOptions
        {
            FrontendBaseUrl = "https://localhost:5173",
            EmailChangeExpirationMinutes = 30
        };
    }
}