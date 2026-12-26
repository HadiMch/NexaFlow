using NexaFlow.API.Options;

namespace NexaFlow.API.Tests.Unit.ExternalAuthentication;

public sealed class ExternalAuthenticationOptionsTests
{
    private readonly ExternalAuthenticationOptionsValidator validator = new();

    [Fact]
    public void Defaults_DisableBothProviders()
    {
        var options = new ExternalAuthenticationOptions();

        Assert.False(options.Google.Enabled);
        Assert.False(options.Microsoft.Enabled);
        Assert.True(validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void EnabledProvider_RequiresCredentials(bool google)
    {
        var options = new ExternalAuthenticationOptions();

        var provider = google ? options.Google : options.Microsoft;

        provider.Enabled = true;

        Assert.True(validator.Validate(null, options).Failed);

        provider.ClientId = "test-client-id";

        Assert.True(validator.Validate(null, options).Failed);

        provider.ClientSecret = "test-client-secret";

        Assert.True(validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(" secret")]
    [InlineData("secret ")]
    [InlineData("secret\nvalue")]
    public void EnabledProvider_RejectsInvalidCredentials(string secret)
    {
        var options = new ExternalAuthenticationOptions();

        options.Google.Enabled = true;
        options.Google.ClientId = "test-client-id";
        options.Google.ClientSecret = secret;

        var result = validator.Validate(null, options);

        Assert.True(result.Failed);
    }

    [Fact]
    public void DisabledProvider_DoesNotRequireCredentials()
    {
        var options = new ExternalAuthenticationOptions();

        options.Google.Enabled = true;
        options.Google.ClientId = "test-client-id";
        options.Google.ClientSecret = "test-client-secret";

        Assert.False(options.Microsoft.Enabled);

        Assert.True(validator.Validate(null, options).Succeeded);
    }
}
