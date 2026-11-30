using Microsoft.AspNetCore.Http;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Unit.Sessions;

public sealed class AccountSessionCookieWritingTests
{
    private const string LegacyCookie = "__Host-NexaFlow.Auth";

    private readonly AccountSessionCookieManager _manager = new();

    private static CookieOptions CreateOptions() => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Lax,
        Path = "/"
    };

    [Fact]
    public void AppendResponseCookie_UsesServerSelectedIdentifier()
    {
        var context = new DefaultHttpContext();
        var selected = Guid.NewGuid();
        var supplied = Guid.NewGuid();

        context.Request.Headers[
            AccountSessionSelector.HeaderName] =
            supplied.ToString("N");

        AccountSessionCookieIssuance.SetSessionId(
            context,
            selected);

        _manager.AppendResponseCookie(
            context,
            LegacyCookie,
            "protected-ticket",
            CreateOptions());

        var cookie = Assert.Single(
            context.Response.Headers.SetCookie);

        Assert.StartsWith(
            AccountSessionSelector.GetCookieName(selected) + "=",
            cookie!);

        Assert.DoesNotContain(
            AccountSessionSelector.GetCookieName(supplied),
            cookie!);
    }

    [Fact]
    public void AppendResponseCookie_PreservesSecurityAttributes()
    {
        var context = new DefaultHttpContext();

        AccountSessionCookieIssuance.SetSessionId(
            context,
            Guid.NewGuid());

        _manager.AppendResponseCookie(
            context,
            LegacyCookie,
            "protected-ticket",
            CreateOptions());

        var cookie = Assert.Single(
            context.Response.Headers.SetCookie)!.ToLowerInvariant();

        Assert.Contains("httponly", cookie);
        Assert.Contains("secure", cookie);
        Assert.Contains("samesite=lax", cookie);
        Assert.Contains("path=/", cookie);
        Assert.DoesNotContain("domain=", cookie);
    }

    [Fact]
    public void AppendResponseCookie_RejectsMissingIssuanceContext()
    {
        var context = new DefaultHttpContext();

        Assert.Throws<InvalidOperationException>(() =>
            _manager.AppendResponseCookie(
                context,
                LegacyCookie,
                "protected-ticket",
                CreateOptions()));

        Assert.Equal(0, context.Response.Headers.SetCookie.Count);
    }

    [Fact]
    public void DeleteCookie_DeletesOnlySelectedSession()
    {
        var context = new DefaultHttpContext();
        var selected = Guid.NewGuid();
        var other = Guid.NewGuid();

        context.Request.Headers.Cookie =
            $"{AccountSessionSelector.GetCookieName(selected)}=first; " +
            $"{AccountSessionSelector.GetCookieName(other)}=second";

        context.Request.Headers[
            AccountSessionSelector.HeaderName] =
            selected.ToString("N");

        _manager.DeleteCookie(
            context,
            LegacyCookie,
            CreateOptions());

        var cookie = Assert.Single(
            context.Response.Headers.SetCookie);

        Assert.StartsWith(
            AccountSessionSelector.GetCookieName(selected) + "=",
            cookie!);

        Assert.DoesNotContain(
            AccountSessionSelector.GetCookieName(other),
            cookie!);

        Assert.Contains(
            "expires=",
            cookie!.ToLowerInvariant());
    }

    [Fact]
    public void DeleteCookie_DoesNothingWithoutSelector()
    {
        var context = new DefaultHttpContext();

        _manager.DeleteCookie(
            context,
            LegacyCookie,
            CreateOptions());

        Assert.Equal(0, context.Response.Headers.SetCookie.Count);
    }

    [Fact]
    public void DeleteCookie_DoesNothingWithInvalidSelector()
    {
        var context = new DefaultHttpContext();

        context.Request.Headers[
            AccountSessionSelector.HeaderName] = "invalid";

        _manager.DeleteCookie(
            context,
            LegacyCookie,
            CreateOptions());

        Assert.Equal(0, context.Response.Headers.SetCookie.Count);
    }
}
