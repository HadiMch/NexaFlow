using NexaFlow.API.Services.ExternalAuthentication;

namespace NexaFlow.API.Tests.Unit.ExternalAuthentication;

public sealed class ExternalAuthenticationIdentityKeyTests
{
    [Fact]
    public void TryCreate_ProducesStableBoundedKey()
    {
        Assert.True(ExternalAuthenticationIdentityKey.TryCreate(
            "Google", "https://accounts.google.com", "subject-123",
            out var first));

        Assert.True(ExternalAuthenticationIdentityKey.TryCreate(
            "Google", "https://accounts.google.com", "subject-123",
            out var second));

        Assert.Equal(first, second);
        Assert.Equal(64, first.Length);
    }

    [Theory]
    [InlineData("Microsoft", "https://accounts.google.com", "subject-123")]
    [InlineData("Google", "https://another-issuer.example", "subject-123")]
    [InlineData("Google", "https://accounts.google.com", "subject-456")]
    [InlineData("Google", "https://accounts.google.com", "Subject-123")]
    public void TryCreate_DistinguishesExternalIdentities(
        string provider,
        string issuer,
        string subject)
    {
        Assert.True(ExternalAuthenticationIdentityKey.TryCreate(
            "Google", "https://accounts.google.com", "subject-123",
            out var original));

        Assert.True(ExternalAuthenticationIdentityKey.TryCreate(
            provider, issuer, subject, out var different));

        Assert.NotEqual(original, different);
    }

    [Theory]
    [InlineData(null, "issuer", "subject")]
    [InlineData("Unknown", "issuer", "subject")]
    [InlineData("Google", null, "subject")]
    [InlineData("Google", "issuer", null)]
    [InlineData("Google", "", "subject")]
    [InlineData("Google", "issuer", "")]
    [InlineData("Google", " issuer", "subject")]
    [InlineData("Google", "issuer", "subject ")]
    [InlineData("Google", "issuer", "sub\nject")]
    public void TryCreate_RejectsInvalidIdentifiers(
        string? provider,
        string? issuer,
        string? subject)
    {
        Assert.False(ExternalAuthenticationIdentityKey.TryCreate(
            provider, issuer, subject, out var key));

        Assert.Empty(key);
    }

    [Fact]
    public void TryCreate_RejectsOversizedIdentifiers()
    {
        Assert.False(ExternalAuthenticationIdentityKey.TryCreate(
            "Google", new string('a', 513), "subject", out _));

        Assert.False(ExternalAuthenticationIdentityKey.TryCreate(
            "Google", "issuer", new string('a', 256), out _));
    }
}
