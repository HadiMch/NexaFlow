using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.ExternalAuthentication;

namespace NexaFlow.API.Tests.Unit.ExternalAuthentication;

public sealed class ExternalAuthenticationAvailabilityTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void IsEnabled_RespectsIndependentProviderConfiguration(
        bool google,
        bool microsoft)
    {
        var options = new ExternalAuthenticationOptions();

        options.Google.Enabled = google;
        options.Google.ClientId = google ? "google-client" : string.Empty;
        options.Google.ClientSecret = google ? "google-secret" : string.Empty;

        options.Microsoft.Enabled = microsoft;
        options.Microsoft.ClientId = microsoft ? "microsoft-client" : string.Empty;
        options.Microsoft.ClientSecret = microsoft ? "microsoft-secret" : string.Empty;

        var service = new ExternalAuthenticationProviderAvailability(
            Microsoft.Extensions.Options.Options.Create(options));

        Assert.Equal(google, service.IsEnabled("Google"));
        Assert.Equal(microsoft, service.IsEnabled("Microsoft"));

        Assert.False(service.IsEnabled(null));
        Assert.False(service.IsEnabled("Unknown"));
        Assert.False(service.IsEnabled("google"));
    }

    [Fact]
    public void IsEnabled_RejectsProvidersWithIncompleteCredentials()
    {
        var options = new ExternalAuthenticationOptions();

        options.Google.Enabled = true;
        options.Google.ClientId = "google-client";

        options.Microsoft.Enabled = true;
        options.Microsoft.ClientSecret = "incomplete-test-secret";

        var service = new ExternalAuthenticationProviderAvailability(
            Microsoft.Extensions.Options.Options.Create(options));

        Assert.False(service.IsEnabled("Google"));
        Assert.False(service.IsEnabled("Microsoft"));
    }
}
