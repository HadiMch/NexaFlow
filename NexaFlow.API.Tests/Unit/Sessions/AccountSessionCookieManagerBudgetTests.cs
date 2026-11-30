using Microsoft.AspNetCore.Http;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Unit.Sessions;

public sealed class AccountSessionCookieManagerBudgetTests
{
    private readonly AccountSessionCookieManager _manager = new();

    private static CookieOptions CreateOptions() => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Lax,
        Path = "/"
    };

    private static DefaultHttpContext CreateContext()
    {
        var context = new DefaultHttpContext();

        AccountSessionCookieIssuance.SetSessionId(
            context,
            Guid.NewGuid());

        return context;
    }

    [Fact]
    public void Append_AcceptsAvailableBrowserCapacity()
    {
        var context = CreateContext();

        _manager.AppendResponseCookie(
            context,
            "__Host-NexaFlow.Auth",
            "protected-ticket",
            CreateOptions());

        Assert.Single(context.Response.Headers.SetCookie);
    }

    [Fact]
    public void Append_RejectsExhaustedSessionCapacity()
    {
        var context = CreateContext();

        context.Request.Headers.Cookie =
            string.Join("; ",
                Enumerable.Range(
                    0,
                    AccountSessionCookieBudget.MaximumSessions)
                .Select(_ =>
                    AccountSessionSelector.GetCookieName(
                        Guid.NewGuid()) + "=ticket"));

        Assert.Throws<AccountSessionCookieBudgetException>(() =>
            _manager.AppendResponseCookie(
                context,
                "__Host-NexaFlow.Auth",
                "protected-ticket",
                CreateOptions()));

        Assert.Equal(
            0,
            context.Response.Headers.SetCookie.Count);
    }

    [Fact]
    public void Append_RejectsExhaustedByteCapacity()
    {
        var context = CreateContext();

        var name =
            AccountSessionSelector.GetCookieName(Guid.NewGuid());

        context.Request.Headers.Cookie =
            $"{name}=chunks-2; " +
            $"{name}C1={new string('a', 3800)}; " +
            $"{name}C2={new string('b', 3800)}";

        Assert.Throws<AccountSessionCookieBudgetException>(() =>
            _manager.AppendResponseCookie(
                context,
                "__Host-NexaFlow.Auth",
                new string('c', 5000),
                CreateOptions()));

        Assert.Equal(
            0,
            context.Response.Headers.SetCookie.Count);
    }

    [Fact]
    public void Append_RejectsTicketExceedingBrowserBudget()
    {
        var context = CreateContext();

        Assert.Throws<AccountSessionCookieBudgetException>(() =>
            _manager.AppendResponseCookie(
                context,
                "__Host-NexaFlow.Auth",
                new string(
                    'a',
                    AccountSessionCookieBounds.MaximumTicketLength),
                CreateOptions()));

        Assert.Equal(
            0,
            context.Response.Headers.SetCookie.Count);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Append_RejectsMissingTicket(string? ticket)
    {
        var context = CreateContext();

        Assert.Throws<ArgumentException>(() =>
            _manager.AppendResponseCookie(
                context,
                "__Host-NexaFlow.Auth",
                ticket,
                CreateOptions()));

        Assert.Equal(
            0,
            context.Response.Headers.SetCookie.Count);
    }
}
