using NexaFlow.API.Options;

namespace NexaFlow.API.Tests.Unit.Passkeys;

public sealed class AccountPasskeyOptionsValidatorTests
{
    private readonly AccountPasskeyOptionsValidator _validator = new();

    private static AccountPasskeyOptions ValidOptions() => new()
    {
        Enabled = true,
        ServerDomain = "localhost",
        ServerName = "NexaFlow",
        Origins = ["https://localhost:5173"],
        ChallengeLifetimeSeconds = 300,
        MaximumPasskeysPerAccount = 10,
    };

    [Fact]
    public void Validate_AcceptsValidEnabledConfiguration()
    {
        var result = _validator.Validate(
            null,
            ValidOptions());

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void Validate_AcceptsDisabledConfigurationWithoutOrigins()
    {
        var options = new AccountPasskeyOptions
        {
            Enabled = false,
            ServerName = "NexaFlow"
        };

        var result = _validator.Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("")]
    [InlineData("https://example.com")]
    [InlineData("example.com/path")]
    public void Validate_RejectsInvalidServerDomain(string domain)
    {
        var options = ValidOptions();
        options.ServerDomain = domain;

        var result = _validator.Validate(null, options);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public void Validate_RejectsMissingHttpsOrigins()
    {
        var options = ValidOptions();
        options.Origins = [];

        var result = _validator.Validate(null, options);

        Assert.False(result.Succeeded);
    }

    [Theory]
    [InlineData("http://localhost:5173")]
    [InlineData("not-an-origin")]
    public void Validate_RejectsInvalidOrigins(string origin)
    {
        var options = ValidOptions();
        options.Origins = [origin];

        var result = _validator.Validate(null, options);

        Assert.False(result.Succeeded);
    }

    [Theory]
    [InlineData(59)]
    [InlineData(601)]
    public void Validate_RejectsChallengeLifetimeOutsideBounds(int seconds)
    {
        var options = ValidOptions();
        options.ChallengeLifetimeSeconds = seconds;

        var result = _validator.Validate(null, options);

        Assert.False(result.Succeeded);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public void Validate_RejectsMaximumPasskeysOutsideBounds(int maximum)
    {
        var options = ValidOptions();
        options.MaximumPasskeysPerAccount = maximum;

        var result = _validator.Validate(null, options);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public void Validate_RejectsMissingServerName()
    {
        var options = ValidOptions();
        options.ServerName = "";

        var result = _validator.Validate(null, options);

        Assert.False(result.Succeeded);
    }
}
