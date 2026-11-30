using Microsoft.AspNetCore.Http;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Unit.Sessions;

public sealed class AccountSessionCookieRetrievalTests
{
    private const string LegacyCookie = "__Host-NexaFlow.Auth";

    private readonly AccountSessionCookieManager _manager = new();

    [Fact]
    public void GetRequestCookie_SelectsOnlyRequestedSession()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var context = new DefaultHttpContext();

        context.Request.Headers.Cookie =
            $"{AccountSessionSelector.GetCookieName(first)}=first-ticket; " +
            $"{AccountSessionSelector.GetCookieName(second)}=second-ticket";

        context.Request.Headers[
            AccountSessionSelector.HeaderName] =
            first.ToString("N");

        Assert.Equal(
            "first-ticket",
            _manager.GetRequestCookie(context, LegacyCookie));
    }

    [Fact]
    public void GetRequestCookie_DoesNotFallBackWhenSelectorMissing()
    {
        var context = new DefaultHttpContext();

        context.Request.Headers.Cookie =
            $"{AccountSessionSelector.GetCookieName(Guid.NewGuid())}=ticket";

        Assert.Null(
            _manager.GetRequestCookie(context, LegacyCookie));
    }

    [Fact]
    public void GetRequestCookie_DoesNotFallBackToAnotherSession()
    {
        var context = new DefaultHttpContext();

        context.Request.Headers.Cookie =
            $"{AccountSessionSelector.GetCookieName(Guid.NewGuid())}=ticket";

        context.Request.Headers[
            AccountSessionSelector.HeaderName] =
            Guid.NewGuid().ToString("N");

        Assert.Null(
            _manager.GetRequestCookie(context, LegacyCookie));
    }

    [Fact]
    public void GetRequestCookie_DoesNotFallBackToLegacyCookie()
    {
        var context = new DefaultHttpContext();

        context.Request.Headers.Cookie =
            $"{LegacyCookie}=legacy-ticket";

        context.Request.Headers[
            AccountSessionSelector.HeaderName] =
            Guid.NewGuid().ToString("N");

        Assert.Null(
            _manager.GetRequestCookie(context, LegacyCookie));
    }

    [Fact]
    public void GetRequestCookie_RejectsMalformedSelector()
    {
        var context = new DefaultHttpContext();

        context.Request.Headers.Cookie =
            $"{LegacyCookie}=legacy-ticket";

        context.Request.Headers[
            AccountSessionSelector.HeaderName] = "invalid";

        Assert.Null(
            _manager.GetRequestCookie(context, LegacyCookie));
    }

    [Fact]
    public void GetRequestCookie_RejectsDuplicateSelectors()
    {
        var context = new DefaultHttpContext();
        var sessionId = Guid.NewGuid();

        context.Request.Headers.Cookie =
            $"{AccountSessionSelector.GetCookieName(sessionId)}=ticket";

        context.Request.Headers[
            AccountSessionSelector.HeaderName] =
            new[] {
                sessionId.ToString("N"),
                sessionId.ToString("N")
            };

        Assert.Null(
            _manager.GetRequestCookie(context, LegacyCookie));
    }
}
