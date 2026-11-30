using Microsoft.AspNetCore.Http;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Unit.Sessions;

public sealed class AccountSessionCookieExpirationTests
{
    [Fact]
    public void TryGetExpiration_RejectsMissingExpiration()
    {
        var context = new DefaultHttpContext();

        Assert.False(
            AccountSessionCookieIssuance.TryGetExpiration(
                context,
                out _));
    }

    [Fact]
    public void SetExpiration_RequiresSelectedSession()
    {
        var context = new DefaultHttpContext();

        Assert.Throws<InvalidOperationException>(() =>
            AccountSessionCookieIssuance.SetExpiration(
                context,
                DateTimeOffset.UtcNow.AddHours(8)));
    }

    [Fact]
    public void SetExpiration_PreservesServerAssignedExpiration()
    {
        var context = new DefaultHttpContext();

        var expiration = DateTimeOffset.UtcNow.AddHours(8);

        AccountSessionCookieIssuance.SetSessionId(
            context,
            Guid.NewGuid());

        AccountSessionCookieIssuance.SetExpiration(
            context,
            expiration);

        Assert.True(
            AccountSessionCookieIssuance.TryGetExpiration(
                context,
                out var actual));

        Assert.Equal(expiration, actual);
    }

    [Fact]
    public void SetExpiration_RejectsOverwritingExpiration()
    {
        var context = new DefaultHttpContext();

        AccountSessionCookieIssuance.SetSessionId(
            context,
            Guid.NewGuid());

        var expiration = DateTimeOffset.UtcNow.AddHours(8);

        AccountSessionCookieIssuance.SetExpiration(
            context,
            expiration);

        Assert.Throws<InvalidOperationException>(() =>
            AccountSessionCookieIssuance.SetExpiration(
                context,
                expiration.AddHours(8)));

        Assert.True(
            AccountSessionCookieIssuance.TryGetExpiration(
                context,
                out var actual));

        Assert.Equal(expiration, actual);
    }

    [Fact]
    public void Expiration_IsIsolatedBetweenRequests()
    {
        var first = new DefaultHttpContext();
        var second = new DefaultHttpContext();

        AccountSessionCookieIssuance.SetSessionId(
            first,
            Guid.NewGuid());

        AccountSessionCookieIssuance.SetExpiration(
            first,
            DateTimeOffset.UtcNow.AddHours(8));

        Assert.False(
            AccountSessionCookieIssuance.TryGetExpiration(
                second,
                out _));
    }

    [Fact]
    public void SetExpiration_NormalizesToUtc()
    {
        var context = new DefaultHttpContext();

        var expiration = DateTimeOffset.UtcNow
            .AddHours(8)
            .ToOffset(TimeSpan.FromHours(2));

        AccountSessionCookieIssuance.SetSessionId(
            context,
            Guid.NewGuid());

        AccountSessionCookieIssuance.SetExpiration(
            context,
            expiration);

        Assert.True(
            AccountSessionCookieIssuance.TryGetExpiration(
                context,
                out var actual));

        Assert.Equal(TimeSpan.Zero, actual.Offset);
        Assert.Equal(expiration.ToUniversalTime(), actual);
    }
}
