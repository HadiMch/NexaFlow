using Microsoft.AspNetCore.DataProtection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Mfa;
using Xunit;

namespace NexaFlow.API.Tests.Unit.Mfa;

public sealed class AccountMfaEncryptionTests
{
    private const string Key =
        "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ";

    [Fact]
    public void Protection_RoundTrips()
    {
        var protector = CreateProtector();

        var encrypted = protector.Protect("account-1", Key);

        Assert.NotEqual(Key, encrypted);
        Assert.DoesNotContain(Key, encrypted);

        Assert.True(protector.TryUnprotect(
            "account-1", encrypted, out var decrypted));

        Assert.Equal(Key, decrypted);
    }

    [Fact]
    public void Protection_RejectsDifferentAccount()
    {
        var protector = CreateProtector();

        var encrypted = protector.Protect("account-1", Key);

        Assert.False(protector.TryUnprotect(
            "account-2", encrypted, out _));
    }

    [Fact]
    public void Protection_RejectsDifferentProvider()
    {
        var encrypted = CreateProtector()
            .Protect("account-1", Key);

        Assert.False(CreateProtector().TryUnprotect(
            "account-1", encrypted, out _));
    }

    [Fact]
    public void Protection_RejectsTamperedCiphertext()
    {
        var protector = CreateProtector();

        var encrypted = protector.Protect("account-1", Key);

        var characters = encrypted.ToCharArray();

        characters[20] =
            characters[20] == 'A' ? 'B' : 'A';

        Assert.False(protector.TryUnprotect(
            "account-1", new string(characters), out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("%%%%")]
    public void Protection_RejectsInvalidCiphertext(string? value)
    {
        Assert.False(CreateProtector().TryUnprotect(
            "account-1", value, out _));
    }

    [Fact]
    public void Protection_RejectsOversizedCiphertext()
    {
        Assert.False(CreateProtector().TryUnprotect(
            "account-1", new string('A', 2049), out _));
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("00000000000000000000000000000000")]
    public void Protection_RejectsInvalidKey(string key)
    {
        Assert.Throws<ArgumentException>(() =>
            CreateProtector().Protect("account-1", key));
    }

    [Fact]
    public void Enrollment_ProtectsKeyAndBindsAccountAndSession()
    {
        var protector = CreateProtector();

        var now = DateTimeOffset.FromUnixTimeSeconds(100000);

        var factory = new AccountMfaEnrollmentFactory(
            new AccountMfaAuthenticatorKeyService(),
            protector,
            new FixedTimeProvider(now));

        var user = CreateUser();
        var sessionId = Guid.NewGuid();

        var (authenticator, result) =
            factory.Create(user, sessionId);

        Assert.Equal(user.Id, authenticator.UserId);
        Assert.Equal(sessionId, authenticator.EnrollmentSessionId);
        Assert.Equal(user.SecurityStamp,
            authenticator.EnrollmentSecurityStamp);

        Assert.Equal(now.UtcDateTime, authenticator.CreatedAt);

        Assert.Equal(
            now.UtcDateTime.AddMinutes(10),
            authenticator.EnrollmentExpiresAt);

        Assert.Equal(authenticator.EnrollmentExpiresAt,
            result.ExpiresAt);

        Assert.Null(authenticator.EnabledAt);
        Assert.Null(authenticator.LastAcceptedTimeStep);

        Assert.False(user.TwoFactorEnabled);

        Assert.NotEqual(result.Key, authenticator.ProtectedKey);

        Assert.True(protector.TryUnprotect(
            user.Id, authenticator.ProtectedKey, out var key));

        Assert.Equal(result.Key, key);

        Assert.StartsWith("otpauth://totp/", result.EnrollmentUri);
        Assert.Contains($"secret={key}", result.EnrollmentUri);
    }

    [Theory]
    [InlineData("inactive")]
    [InlineData("unconfirmed")]
    [InlineData("enabled")]
    [InlineData("missing-stamp")]
    [InlineData("missing-email")]
    [InlineData("missing-id")]
    [InlineData("empty-session")]
    public void Enrollment_RejectsIneligibleAccounts(string state)
    {
        var user = CreateUser();
        var sessionId = Guid.NewGuid();

        switch (state)
        {
            case "inactive":
                user.IsActive = false;
                break;
            case "unconfirmed":
                user.EmailConfirmed = false;
                break;
            case "enabled":
                user.TwoFactorEnabled = true;
                break;
            case "missing-stamp":
                user.SecurityStamp = null;
                break;
            case "missing-email":
                user.Email = null;
                break;
            case "missing-id":
                user.Id = string.Empty;
                break;
            case "empty-session":
                sessionId = Guid.Empty;
                break;
        }

        var factory = new AccountMfaEnrollmentFactory(
            new AccountMfaAuthenticatorKeyService(),
            CreateProtector(),
            TimeProvider.System);

        Assert.Throws<InvalidOperationException>(() =>
            factory.Create(user, sessionId));
    }

    private static ApplicationUser CreateUser() => new()
    {
        Id = "account-1",
        Email = "test@example.com",
        EmailConfirmed = true,
        IsActive = true,
        SecurityStamp = Guid.NewGuid().ToString("N")
    };

    private static AccountMfaKeyProtector CreateProtector() =>
        new(new EphemeralDataProtectionProvider());

    private sealed class FixedTimeProvider(
        DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
