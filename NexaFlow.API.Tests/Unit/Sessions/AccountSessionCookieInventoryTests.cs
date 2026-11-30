using Microsoft.AspNetCore.Http;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Unit.Sessions;

public sealed class AccountSessionCookieInventoryTests
{
    private static IReadOnlyCollection<Guid> GetSessions(
        params string[] cookies)
    {
        var context = new DefaultHttpContext();

        context.Request.Headers.Cookie =
            string.Join("; ", cookies);

        return AccountSessionCookieInventory.GetSessionIds(
            context.Request.Cookies);
    }

    [Fact]
    public void GetSessionIds_AcceptsRecognizedSessionCookie()
    {
        var id = Guid.NewGuid();
        var name = AccountSessionSelector.GetCookieName(id);

        Assert.Equal(
            id,
            Assert.Single(GetSessions($"{name}=ticket")));
    }

    [Fact]
    public void GetSessionIds_DeduplicatesCookieChunks()
    {
        var id = Guid.NewGuid();
        var name = AccountSessionSelector.GetCookieName(id);

        var sessions = GetSessions(
            $"{name}=chunks-2",
            $"{name}C1=first",
            $"{name}C2=second");

        Assert.Equal(id, Assert.Single(sessions));
    }

    [Fact]
    public void GetSessionIds_RecognizesOrphanedChunks()
    {
        var id = Guid.NewGuid();
        var name = AccountSessionSelector.GetCookieName(id);

        Assert.Equal(
            id,
            Assert.Single(GetSessions($"{name}C4=orphaned")));
    }

    [Fact]
    public void GetSessionIds_DistinguishesIndependentSessions()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        var sessions = GetSessions(
            AccountSessionSelector.GetCookieName(first) + "=first",
            AccountSessionSelector.GetCookieName(second) + "=second");

        Assert.Equal(2, sessions.Count);
        Assert.Contains(first, sessions);
        Assert.Contains(second, sessions);
    }

    [Theory]
    [InlineData("C0")]
    [InlineData("C5")]
    [InlineData("C01")]
    [InlineData("C999999")]
    [InlineData("invalid")]
    public void GetSessionIds_RejectsUnrecognizedSuffix(
        string suffix)
    {
        var name = AccountSessionSelector.GetCookieName(
            Guid.NewGuid());

        Assert.Empty(GetSessions($"{name}{suffix}=ticket"));
    }

    [Theory]
    [InlineData("theme=dark")]
    [InlineData("__Host-NexaFlow.Auth=legacy")]
    [InlineData("__Host-NexaFlow.Auth.invalid=ticket")]
    [InlineData("__Host-NexaFlow.Auth.00000000000000000000000000000000=ticket")]
    public void GetSessionIds_IgnoresUnrecognizedCookies(
        string cookie)
    {
        Assert.Empty(GetSessions(cookie));
    }

    [Fact]
    public void GetSessionIds_AcceptsEmptyCookieCollection()
    {
        Assert.Empty(GetSessions());
    }
}
