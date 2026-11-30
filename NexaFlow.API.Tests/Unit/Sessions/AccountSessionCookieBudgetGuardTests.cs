using Microsoft.AspNetCore.Http;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Unit.Sessions;

public sealed class AccountSessionCookieBudgetGuardTests
{
    [Fact]
    public void EnsureCanIssue_AcceptsAvailableCapacity()
    {
        var context = new DefaultHttpContext();

        AccountSessionCookieBudgetGuard.EnsureCanIssue(
            context,
            Guid.NewGuid(),
            1500);

        Assert.Equal(
            0,
            context.Response.Headers.SetCookie.Count);
    }

    [Fact]
    public void EnsureCanIssue_RejectsSessionLimit()
    {
        var context = new DefaultHttpContext();

        context.Request.Headers.Cookie =
            string.Join("; ",
                Enumerable.Range(
                    0,
                    AccountSessionCookieBudget.MaximumSessions)
                .Select(_ =>
                    AccountSessionSelector.GetCookieName(
                        Guid.NewGuid()) + "=ticket"));

        Assert.Throws<AccountSessionCookieBudgetException>(() =>
            AccountSessionCookieBudgetGuard.EnsureCanIssue(
                context,
                Guid.NewGuid(),
                1500));

        Assert.Equal(
            0,
            context.Response.Headers.SetCookie.Count);
    }

    [Fact]
    public void EnsureCanIssue_RejectsAggregateByteLimit()
    {
        var context = new DefaultHttpContext();

        var name =
            AccountSessionSelector.GetCookieName(Guid.NewGuid());

        context.Request.Headers.Cookie =
            $"{name}=chunks-2; " +
            $"{name}C1={new string('a', 3800)}; " +
            $"{name}C2={new string('b', 3800)}";

        Assert.Throws<AccountSessionCookieBudgetException>(() =>
            AccountSessionCookieBudgetGuard.EnsureCanIssue(
                context,
                Guid.NewGuid(),
                5000));

        Assert.Equal(
            0,
            context.Response.Headers.SetCookie.Count);
    }

    [Fact]
    public void EnsureCanIssue_RejectsTicketExceedingBrowserBudget()
    {
        var context = new DefaultHttpContext();

        Assert.Throws<AccountSessionCookieBudgetException>(() =>
            AccountSessionCookieBudgetGuard.EnsureCanIssue(
                context,
                Guid.NewGuid(),
                AccountSessionCookieBounds.MaximumTicketLength));

        Assert.Equal(
            0,
            context.Response.Headers.SetCookie.Count);
    }
}
