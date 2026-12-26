using NexaFlow.API.Services.Sessions;
using Xunit;

namespace NexaFlow.API.Tests.Unit.Sessions;

public sealed class AccountSessionLifetimePolicyTests
{
    [Fact]
    public void DefaultSessionLifetimeRemainsEightHours()
    {
        Assert.Equal(
            TimeSpan.FromHours(8),
            AccountSessionAuthentication.Lifetime);
    }

    [Fact]
    public void PersistentSessionLifetimeIsThirtyDays()
    {
        Assert.Equal(
            TimeSpan.FromDays(30),
            AccountSessionAuthentication.PersistentLifetime);
    }

    [Theory]
    [InlineData(false, 8)]
    [InlineData(true, 720)]
    public void ResolvesLifetimeFromPersistencePreference(
        bool isPersistent,
        int expectedHours)
    {
        Assert.Equal(
            TimeSpan.FromHours(expectedHours),
            AccountSessionAuthentication.GetLifetime(isPersistent));
    }

    [Fact]
    public void PersistentLifetimeExceedsDefaultLifetime()
    {
        Assert.True(
            AccountSessionAuthentication.PersistentLifetime >
            AccountSessionAuthentication.Lifetime);
    }
}
