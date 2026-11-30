using NexaFlow.API.Services.Sessions;

namespace NexaFlow.API.Tests.Unit.Sessions;

public sealed class AccountSessionSelectorTests
{
    [Fact]
    public void TryParse_AcceptsCanonicalSessionIdentifier()
    {
        var expected = Guid.NewGuid();

        Assert.True(
            AccountSessionSelector.TryParse(
                expected.ToString("N"),
                out var actual));

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid")]
    [InlineData("00000000000000000000000000000000")]
    [InlineData("11111111-1111-4111-8111-111111111111")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa;")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa=")]
    public void TryParse_RejectsInvalidIdentifiers(string? value)
    {
        Assert.False(
            AccountSessionSelector.TryParse(value, out _));
    }

    [Fact]
    public void GetCookieName_UsesSecureHostPrefix()
    {
        var sessionId = Guid.NewGuid();

        Assert.Equal(
            "__Host-NexaFlow.Auth." + sessionId.ToString("N"),
            AccountSessionSelector.GetCookieName(sessionId));
    }

    [Fact]
    public void GetCookieName_RejectsEmptyIdentifier()
    {
        Assert.Throws<ArgumentException>(() =>
            AccountSessionSelector.GetCookieName(Guid.Empty));
    }

    [Fact]
    public void GetCookieName_DistinguishesIndependentSessions()
    {
        Assert.NotEqual(
            AccountSessionSelector.GetCookieName(Guid.NewGuid()),
            AccountSessionSelector.GetCookieName(Guid.NewGuid()));
    }
}
