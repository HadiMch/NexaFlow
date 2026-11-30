using Microsoft.AspNetCore.Http;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Unit.Sessions;

public sealed class AccountSessionAuthenticatedContextTests
{
    [Fact]
    public void TryGetSessionId_RejectsMissingContext()
    {
        var context = new DefaultHttpContext();

        Assert.False(
            AccountSessionAuthenticatedContext.TryGetSessionId(
                context,
                out var sessionId));

        Assert.Equal(Guid.Empty, sessionId);
    }

    [Fact]
    public void SetSessionId_PreservesValidatedSession()
    {
        var context = new DefaultHttpContext();
        var expected = Guid.NewGuid();

        AccountSessionAuthenticatedContext.SetSessionId(
            context,
            expected);

        Assert.True(
            AccountSessionAuthenticatedContext.TryGetSessionId(
                context,
                out var actual));

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void SetSessionId_RejectsEmptyIdentifier()
    {
        Assert.Throws<ArgumentException>(() =>
            AccountSessionAuthenticatedContext.SetSessionId(
                new DefaultHttpContext(),
                Guid.Empty));
    }

    [Fact]
    public void SetSessionId_AllowsSameValidatedSession()
    {
        var context = new DefaultHttpContext();
        var sessionId = Guid.NewGuid();

        AccountSessionAuthenticatedContext.SetSessionId(
            context,
            sessionId);

        AccountSessionAuthenticatedContext.SetSessionId(
            context,
            sessionId);

        Assert.True(
            AccountSessionAuthenticatedContext.TryGetSessionId(
                context,
                out var actual));

        Assert.Equal(sessionId, actual);
    }

    [Fact]
    public void SetSessionId_RejectsChangingValidatedSession()
    {
        var context = new DefaultHttpContext();

        AccountSessionAuthenticatedContext.SetSessionId(
            context,
            Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() =>
            AccountSessionAuthenticatedContext.SetSessionId(
                context,
                Guid.NewGuid()));
    }

    [Fact]
    public void ValidatedSession_IsIsolatedBetweenRequests()
    {
        var first = new DefaultHttpContext();
        var second = new DefaultHttpContext();

        AccountSessionAuthenticatedContext.SetSessionId(
            first,
            Guid.NewGuid());

        Assert.False(
            AccountSessionAuthenticatedContext.TryGetSessionId(
                second,
                out _));
    }

    [Fact]
    public void ValidatedSession_DoesNotTrustRequestHeader()
    {
        var context = new DefaultHttpContext();

        context.Request.Headers[
            AccountSessionSelector.HeaderName] =
            Guid.NewGuid().ToString("N");

        Assert.False(
            AccountSessionAuthenticatedContext.TryGetSessionId(
                context,
                out _));
    }
}
