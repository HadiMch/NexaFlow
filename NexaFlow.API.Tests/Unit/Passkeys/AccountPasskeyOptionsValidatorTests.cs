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
        MaximumPasskeysPerAccount = 10
    };

    [Fact]
    public void Validate_AcceptsValidEnabledConfiguration()
    {
        Assert.True(_validator.Validate(null, ValidOptions()).Succeeded);
    }

    [Fact]
    public void Validate_AcceptsDisabledConfigurationWithoutOrigins()
    {
        var options = new AccountPasskeyOptions
        {
            Enabled = false,
            ServerName = "NexaFlow"
        };

        Assert.True(_validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData("")]
    [InlineData("https://example.com")]
    [InlineData("example.com/path")]
    [InlineData("example.com:443")]
    [InlineData("example.com.")]
    [InlineData("127.0.0.1")]
    public void Validate_RejectsInvalidServerDomain(string domain)
    {
        var options = ValidOptions();
        options.ServerDomain = domain;

        Assert.False(_validator.Validate(null, options).Succeeded);
    }

    [Fact]
    public void Validate_RejectsMissingHttpsOrigins()
    {
        var options = ValidOptions();
        options.Origins = [];

        Assert.False(_validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData("http://localhost:5173")]
    [InlineData("not-an-origin")]
    [InlineData("https://localhost/login")]
    [InlineData("https://user@localhost")]
    [InlineData("https://localhost?next=login")]
    [InlineData("https://localhost#fragment")]
    public void Validate_RejectsInvalidOrigins(string origin)
    {
        var options = ValidOptions();
        options.Origins = [origin];

        Assert.False(_validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData("https://example.org")]
    [InlineData("https://example.com.attacker.net")]
    public void Validate_RejectsOriginOutsideRpId(string origin)
    {
        var options = ValidOptions();
        options.ServerDomain = "example.com";
        options.Origins = [origin];

        Assert.False(_validator.Validate(null, options).Succeeded);
    }

    [Fact]
    public void Validate_AcceptsSubdomainOrigin()
    {
        var options = ValidOptions();
        options.ServerDomain = "example.com";
        options.Origins = ["https://app.example.com"];

        Assert.True(_validator.Validate(null, options).Succeeded);
    }

    [Fact]
    public void Validate_RejectsParentOriginWhenRpIdIsSubdomain()
    {
        var options = ValidOptions();
        options.ServerDomain = "app.example.com";
        options.Origins = ["https://example.com"];

        Assert.False(_validator.Validate(null, options).Succeeded);
    }

    [Fact]
    public void Validate_AcceptsCustomPortOnMatchingOrigin()
    {
        var options = ValidOptions();
        options.ServerDomain = "example.com";
        options.Origins = ["https://app.example.com:8443"];

        Assert.True(_validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData(59)]
    [InlineData(601)]
    public void Validate_RejectsChallengeLifetimeOutsideBounds(int seconds)
    {
        var options = ValidOptions();
        options.ChallengeLifetimeSeconds = seconds;

        Assert.False(_validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public void Validate_RejectsMaximumPasskeysOutsideBounds(int maximum)
    {
        var options = ValidOptions();
        options.MaximumPasskeysPerAccount = maximum;

        Assert.False(_validator.Validate(null, options).Succeeded);
    }

    [Fact]
    public void Validate_RejectsMissingServerName()
    {
        var options = ValidOptions();
        options.ServerName = "";

        Assert.False(_validator.Validate(null, options).Succeeded);
    }
}
