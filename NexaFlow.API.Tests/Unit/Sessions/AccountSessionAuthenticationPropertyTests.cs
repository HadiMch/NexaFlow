using Microsoft.AspNetCore.Authentication;
using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Unit.Sessions;

public sealed class AccountSessionAuthenticationPropertyTests
{
    [Fact]
    public void TryGetSessionId_RejectsMissingProperties()
    {
        Assert.False(
            AccountSessionAuthentication.TryGetSessionId(
                null,
                out _));
    }

    [Fact]
    public void TryGetSessionId_RejectsMissingIdentifier()
    {
        var properties = new AuthenticationProperties();

        Assert.False(
            AccountSessionAuthentication.TryGetSessionId(
                properties,
                out _));
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    [InlineData("123456781234123412341234567890ab")]
    public void TryGetSessionId_RejectsInvalidIdentifier(
        string value)
    {
        var properties = new AuthenticationProperties();

        properties.Items[
            AccountSessionAuthentication.SessionIdKey] = value;

        Assert.False(
            AccountSessionAuthentication.TryGetSessionId(
                properties,
                out _));
    }

    [Fact]
    public void TryGetSessionId_AcceptsValidIdentifier()
    {
        var expected = Guid.NewGuid();

        var properties = new AuthenticationProperties();

        properties.Items[
            AccountSessionAuthentication.SessionIdKey] =
            expected.ToString("D");

        Assert.True(
            AccountSessionAuthentication.TryGetSessionId(
                properties,
                out var actual));

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void Lifetime_RemainsFixedAtEightHours()
    {
        Assert.Equal(
            TimeSpan.FromHours(8),
            AccountSessionAuthentication.Lifetime);
    }
}
