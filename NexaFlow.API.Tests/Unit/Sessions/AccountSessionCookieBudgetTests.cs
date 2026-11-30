using Microsoft.AspNetCore.Http;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Unit.Sessions;

public sealed class AccountSessionCookieBudgetTests
{
    private static IRequestCookieCollection CreateCookies(
        params string[] cookies)
    {
        var context = new DefaultHttpContext();

        context.Request.Headers.Cookie =
            string.Join("; ", cookies);

        return context.Request.Cookies;
    }

    [Fact]
    public void CanIssue_AcceptsEmptyBrowser()
    {
        Assert.True(
            AccountSessionCookieBudget.CanIssue(
                CreateCookies(),
                1500));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(12001)]
    [InlineData(int.MaxValue)]
    public void CanIssue_RejectsInvalidAdditionalSize(
        int size)
    {
        Assert.False(
            AccountSessionCookieBudget.CanIssue(
                CreateCookies(),
                size));
    }

    [Fact]
    public void CanIssue_AcceptsBelowSessionLimit()
    {
        var cookies = Enumerable.Range(
                0,
                AccountSessionCookieBudget.MaximumSessions - 1)
            .Select(_ =>
                AccountSessionSelector.GetCookieName(
                    Guid.NewGuid()) + "=ticket")
            .ToArray();

        Assert.True(
            AccountSessionCookieBudget.CanIssue(
                CreateCookies(cookies),
                1500));
    }

    [Fact]
    public void CanIssue_RejectsMaximumSessionCount()
    {
        var cookies = Enumerable.Range(
                0,
                AccountSessionCookieBudget.MaximumSessions)
            .Select(_ =>
                AccountSessionSelector.GetCookieName(
                    Guid.NewGuid()) + "=ticket")
            .ToArray();

        Assert.False(
            AccountSessionCookieBudget.CanIssue(
                CreateCookies(cookies),
                1500));
    }

    [Fact]
    public void CanIssue_CountsChunksAsOneSession()
    {
        var name =
            AccountSessionSelector.GetCookieName(Guid.NewGuid());

        Assert.True(
            AccountSessionCookieBudget.CanIssue(
                CreateCookies(
                    $"{name}=chunks-4",
                    $"{name}C1=first",
                    $"{name}C2=second",
                    $"{name}C3=third",
                    $"{name}C4=fourth"),
                1500));
    }

    [Fact]
    public void CanIssue_RejectsExcessiveAggregateSize()
    {
        var name =
            AccountSessionSelector.GetCookieName(Guid.NewGuid());

        Assert.False(
            AccountSessionCookieBudget.CanIssue(
                CreateCookies(
                    $"{name}=chunks-3",
                    $"{name}C1={new string('a', 3800)}",
                    $"{name}C2={new string('b', 3800)}",
                    $"{name}C3={new string('c', 3800)}"),
                1500));
    }

    [Fact]
    public void CanIssue_CountsMalformedAuthenticationCookies()
    {
        var name =
            AccountSessionSelector.CookiePrefix + "invalid";

        Assert.False(
            AccountSessionCookieBudget.CanIssue(
                CreateCookies(
                    $"{name}={new string('a', 11000)}"),
                1500));
    }

    [Fact]
    public void CanIssue_IgnoresUnrelatedCookies()
    {
        Assert.True(
            AccountSessionCookieBudget.CanIssue(
                CreateCookies(
                    "theme=dark",
                    "preference=enabled"),
                1500));
    }

    [Fact]
    public void CanIssue_RejectsOrphanedChunkSessionLimit()
    {
        var cookies = Enumerable.Range(
                0,
                AccountSessionCookieBudget.MaximumSessions)
            .Select(_ =>
                AccountSessionSelector.GetCookieName(
                    Guid.NewGuid()) + "C1=orphaned")
            .ToArray();

        Assert.False(
            AccountSessionCookieBudget.CanIssue(
                CreateCookies(cookies),
                1500));
    }
}
