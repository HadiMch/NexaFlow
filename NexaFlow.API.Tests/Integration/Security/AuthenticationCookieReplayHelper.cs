using System.Net.Http.Headers;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Integration.Security;

internal static class AuthenticationCookieReplayHelper
{
    public static bool Attach(
        HttpRequestHeaders headers,
        string cookie)
    {
        var separator = cookie.IndexOf('=');

        Assert.True(separator > 0);

        var name = cookie[..separator];

        Assert.StartsWith(
            AccountSessionSelector.CookiePrefix,
            name);

        var sessionId =
            name[AccountSessionSelector.CookiePrefix.Length..];

        Assert.True(AccountSessionSelector.TryParse(
            sessionId,
            out _));

        headers.Remove(AccountSessionSelector.HeaderName);

        headers.Add(
            AccountSessionSelector.HeaderName,
            sessionId);

        return headers.TryAddWithoutValidation(
            "Cookie",
            cookie);
    }
}
