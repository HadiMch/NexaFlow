using Microsoft.AspNetCore.Http;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Unit.Sessions;

public sealed class AccountSessionCookieWriterTests
{
    private static CookieOptions CreateOptions() => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Lax,
        Path = "/"
    };

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invalid ticket")]
    [InlineData("invalid;ticket")]
    [InlineData("invalid=ticket")]
    [InlineData("chunks-2")]
    public void Append_RejectsInvalidTicket(string? value)
    {
        var context = new DefaultHttpContext();

        Assert.Throws<ArgumentException>(() =>
            AccountSessionCookieWriter.Append(
                context,
                AccountSessionSelector.GetCookieName(Guid.NewGuid()),
                value,
                CreateOptions()));

        Assert.Equal(
            0,
            context.Response.Headers.SetCookie.Count);
    }

    [Fact]
    public void Append_RejectsOversizedTicketWithoutWritingCookies()
    {
        var context = new DefaultHttpContext();

        var ticket = new string(
            'a',
            AccountSessionCookieBounds.MaximumTicketLength + 1);

        Assert.Throws<ArgumentException>(() =>
            AccountSessionCookieWriter.Append(
                context,
                AccountSessionSelector.GetCookieName(Guid.NewGuid()),
                ticket,
                CreateOptions()));

        Assert.Equal(
            0,
            context.Response.Headers.SetCookie.Count);
    }

    [Fact]
    public void Append_AcceptsExactMaximumTicketLength()
    {
        var sessionId = Guid.NewGuid();
        var context = new DefaultHttpContext();

        var name =
            AccountSessionSelector.GetCookieName(sessionId);

        var ticket = new string(
            'a',
            AccountSessionCookieBounds.MaximumTicketLength);

        AccountSessionCookieWriter.Append(
            context,
            name,
            ticket,
            CreateOptions());

        Assert.Equal(
            AccountSessionCookieBounds.MaximumChunks + 1,
            context.Response.Headers.SetCookie.Count);

        var requestContext = new DefaultHttpContext();

        requestContext.Request.Headers.Cookie =
            string.Join(
                "; ",
                context.Response.Headers.SetCookie
                    .Select(cookie => cookie!.Split(';', 2)[0]));

        requestContext.Request.Headers[
            AccountSessionSelector.HeaderName] =
            sessionId.ToString("N");

        Assert.Equal(
            ticket,
            new AccountSessionCookieManager()
                .GetRequestCookie(
                    requestContext,
                    "__Host-NexaFlow.Auth"));
    }

    [Theory]
    [InlineData("chunks-2147483647")]
    [InlineData("chunks-invalid")]
    [InlineData("chunks-0")]
    public void Delete_IgnoresUntrustedChunkMetadata(
        string metadata)
    {
        var context = new DefaultHttpContext();

        var selected =
            AccountSessionSelector.GetCookieName(Guid.NewGuid());

        var other =
            AccountSessionSelector.GetCookieName(Guid.NewGuid());

        context.Request.Headers.Cookie =
            $"{selected}={metadata}; " +
            $"{selected}C1=first; " +
            $"{selected}C4=fourth; " +
            $"{other}=other-ticket; " +
            $"{other}C1=other-chunk";

        AccountSessionCookieWriter.Delete(
            context,
            selected,
            CreateOptions());

        var cookies = context.Response.Headers.SetCookie
            .Select(cookie => cookie!)
            .ToArray();

        Assert.Equal(3, cookies.Length);

        Assert.Contains(
            cookies,
            cookie => cookie.StartsWith(selected + "="));

        Assert.Contains(
            cookies,
            cookie => cookie.StartsWith(selected + "C1="));

        Assert.Contains(
            cookies,
            cookie => cookie.StartsWith(selected + "C4="));

        Assert.All(cookies, cookie =>
        {
            Assert.StartsWith(selected, cookie);
            Assert.DoesNotContain(other, cookie);
            Assert.Contains(
                "expires=",
                cookie.ToLowerInvariant());
        });
    }
}
