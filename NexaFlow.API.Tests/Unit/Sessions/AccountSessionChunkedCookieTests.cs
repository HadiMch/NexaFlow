using Microsoft.AspNetCore.Http;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Unit.Sessions;

public sealed class AccountSessionChunkedCookieTests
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

    private static DefaultHttpContext CreateContext(
        Guid sessionId,
        string cookies)
    {
        var context = new DefaultHttpContext();

        context.Request.Headers.Cookie = cookies;

        context.Request.Headers[
            AccountSessionSelector.HeaderName] =
            sessionId.ToString("N");

        return context;
    }

    [Fact]
    public void AppendResponseCookie_ChunksLargeTickets()
    {
        var sessionId = Guid.NewGuid();
        var context = new DefaultHttpContext();
        var ticket = new string('a', 10000);

        AccountSessionCookieIssuance.SetSessionId(
            context,
            sessionId);

        _manager.AppendResponseCookie(
            context,
            LegacyCookie,
            ticket,
            CreateOptions());

        var name =
            AccountSessionSelector.GetCookieName(sessionId);

        var cookies = context.Response.Headers.SetCookie
            .Select(value => value!)
            .ToArray();

        Assert.True(cookies.Length > 1);

        Assert.Contains(
            cookies,
            cookie => cookie.StartsWith(
                name + "=chunks-",
                StringComparison.Ordinal));

        Assert.All(cookies, cookie =>
        {
            Assert.StartsWith(name, cookie);

            var normalized = cookie.ToLowerInvariant();

            Assert.Contains("httponly", normalized);
            Assert.Contains("secure", normalized);
            Assert.Contains("path=/", normalized);
            Assert.Contains("samesite=lax", normalized);
            Assert.DoesNotContain("domain=", normalized);
        });
    }

    [Fact]
    public void GetRequestCookie_ReassemblesOnlySelectedChunks()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        var firstName =
            AccountSessionSelector.GetCookieName(first);

        var secondName =
            AccountSessionSelector.GetCookieName(second);

        var context = CreateContext(
            first,
            $"{firstName}=chunks-2; " +
            $"{firstName}C1=first-part; " +
            $"{firstName}C2=second-part; " +
            $"{secondName}=chunks-2; " +
            $"{secondName}C1=unrelated-first; " +
            $"{secondName}C2=unrelated-second");

        Assert.Equal(
            "first-partsecond-part",
            _manager.GetRequestCookie(
                context,
                LegacyCookie));
    }

    [Fact]
    public void DeleteCookie_RemovesOnlySelectedCookieAndChunks()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        var firstName =
            AccountSessionSelector.GetCookieName(first);

        var secondName =
            AccountSessionSelector.GetCookieName(second);

        var context = CreateContext(
            first,
            $"{firstName}=chunks-2; " +
            $"{firstName}C1=first-part; " +
            $"{firstName}C2=second-part; " +
            $"{secondName}=chunks-2; " +
            $"{secondName}C1=unrelated-first; " +
            $"{secondName}C2=unrelated-second");

        _manager.DeleteCookie(
            context,
            LegacyCookie,
            CreateOptions());

        var cookies = context.Response.Headers.SetCookie
            .Select(value => value!)
            .ToArray();

        Assert.Equal(3, cookies.Length);

        Assert.Contains(
            cookies,
            cookie => cookie.StartsWith(firstName + "="));

        Assert.Contains(
            cookies,
            cookie => cookie.StartsWith(firstName + "C1="));

        Assert.Contains(
            cookies,
            cookie => cookie.StartsWith(firstName + "C2="));

        Assert.All(cookies, cookie =>
        {
            Assert.StartsWith(firstName, cookie);
            Assert.DoesNotContain(secondName, cookie);
            Assert.Contains(
                "expires=",
                cookie.ToLowerInvariant());
        });
    }
}
