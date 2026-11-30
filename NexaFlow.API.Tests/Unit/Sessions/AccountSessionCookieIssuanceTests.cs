using Microsoft.AspNetCore.Http;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Unit.Sessions;

public sealed class AccountSessionCookieIssuanceTests
{
    [Fact]
    public void TryGetSessionId_RejectsMissingIssuanceContext()
    {
        var context = new DefaultHttpContext();

        Assert.False(
            AccountSessionCookieIssuance.TryGetSessionId(
                context,
                out var sessionId));

        Assert.Equal(Guid.Empty, sessionId);
    }

    [Fact]
    public void SetSessionId_PreservesServerSelectedIdentifier()
    {
        var context = new DefaultHttpContext();
        var expected = Guid.NewGuid();

        AccountSessionCookieIssuance.SetSessionId(
            context,
            expected);

        Assert.True(
            AccountSessionCookieIssuance.TryGetSessionId(
                context,
                out var actual));

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void SetSessionId_RejectsEmptyIdentifier()
    {
        var context = new DefaultHttpContext();

        Assert.Throws<ArgumentException>(() =>
            AccountSessionCookieIssuance.SetSessionId(
                context,
                Guid.Empty));
    }

    [Fact]
    public void SetSessionId_RejectsOverwritingExistingIdentifier()
    {
        var context = new DefaultHttpContext();
        var first = Guid.NewGuid();

        AccountSessionCookieIssuance.SetSessionId(
            context,
            first);

        Assert.Throws<InvalidOperationException>(() =>
            AccountSessionCookieIssuance.SetSessionId(
                context,
                Guid.NewGuid()));

        Assert.True(
            AccountSessionCookieIssuance.TryGetSessionId(
                context,
                out var actual));

        Assert.Equal(first, actual);
    }

    [Fact]
    public void IssuanceContext_IsIsolatedBetweenRequests()
    {
        var first = new DefaultHttpContext();
        var second = new DefaultHttpContext();

        AccountSessionCookieIssuance.SetSessionId(
            first,
            Guid.NewGuid());

        Assert.False(
            AccountSessionCookieIssuance.TryGetSessionId(
                second,
                out _));
    }

    [Fact]
    public void IssuanceContext_DoesNotTrustClientSelector()
    {
        var context = new DefaultHttpContext();

        context.Request.Headers[
            AccountSessionSelector.HeaderName] =
            Guid.NewGuid().ToString("N");

        Assert.False(
            AccountSessionCookieIssuance.TryGetSessionId(
                context,
                out _));
    }
}
