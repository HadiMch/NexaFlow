using Microsoft.AspNetCore.Http;
using NexaFlow.API.Services.ExternalAuthentication;

namespace NexaFlow.API.Tests.Unit.ExternalAuthentication;

public sealed class ExternalAuthenticationMfaCookieTests
{
    [Fact]
    public void CreateOptions_UsesHostOnlySecureHttpOnlyStrictCookie()
    {
        var expires = DateTime.UtcNow.AddMinutes(5);

        var options =
            ExternalAuthenticationMfaCookie.CreateOptions(expires);

        Assert.StartsWith("__Host-", ExternalAuthenticationMfaCookie.Name);
        Assert.True(options.HttpOnly);
        Assert.True(options.Secure);
        Assert.Equal(SameSiteMode.Strict, options.SameSite);
        Assert.Equal("/", options.Path);
        Assert.Null(options.Domain);
        Assert.Equal(
            new DateTimeOffset(expires),
            options.Expires);
    }

    [Fact]
    public void DeleteOptions_UsesMatchingCookieScope()
    {
        var options =
            ExternalAuthenticationMfaCookie.DeleteOptions();

        Assert.True(options.HttpOnly);
        Assert.True(options.Secure);
        Assert.Equal(SameSiteMode.Strict, options.SameSite);
        Assert.Equal("/", options.Path);
        Assert.Equal(TimeSpan.Zero, options.MaxAge);
    }
}
