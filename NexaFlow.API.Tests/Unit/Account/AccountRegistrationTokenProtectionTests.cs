using Microsoft.AspNetCore.DataProtection;
using NexaFlow.API.Services.Account;
using Xunit;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationTokenProtectionTests
{
    private readonly AccountRegistrationTokenService tokens =
        new(new AccountVerificationTokenService());

    [Fact]
    public void ValidToken_RoundTrips()
    {
        var protector = CreateProtector();
        var id = Guid.NewGuid();
        var token = tokens.GenerateToken();

        var encrypted = protector.Protect(id, token);

        Assert.NotEqual(token, encrypted);
        Assert.DoesNotContain(token, encrypted);

        Assert.True(
            protector.TryUnprotect(id, encrypted, out var recovered));

        Assert.Equal(token, recovered);
    }

    [Fact]
    public void DifferentRequest_CannotDecryptToken()
    {
        var protector = CreateProtector();

        var encrypted = protector.Protect(
            Guid.NewGuid(), tokens.GenerateToken());

        Assert.False(protector.TryUnprotect(
            Guid.NewGuid(), encrypted, out var recovered));

        Assert.Empty(recovered);
    }

    [Fact]
    public void DifferentProvider_CannotDecryptToken()
    {
        var id = Guid.NewGuid();

        var encrypted = CreateProtector()
            .Protect(id, tokens.GenerateToken());

        Assert.False(CreateProtector()
            .TryUnprotect(id, encrypted, out _));
    }

    [Fact]
    public void DifferentPurpose_CannotDecryptToken()
    {
        var provider = new EphemeralDataProtectionProvider();
        var protector = new AccountRegistrationTokenProtector(
            provider, tokens);

        var id = Guid.NewGuid();

        var encrypted = provider.CreateProtector(
                "NexaFlow.WorkspaceInvitations.DeliveryToken.v1",
                id.ToString("N"))
            .Protect(tokens.GenerateToken());

        Assert.False(protector.TryUnprotect(
            id, encrypted, out _));
    }

    [Fact]
    public void TamperedCiphertext_IsRejected()
    {
        var protector = CreateProtector();
        var id = Guid.NewGuid();

        var encrypted = protector.Protect(
            id, tokens.GenerateToken());

        var index = encrypted.Length / 2;

        var replacement = encrypted[index] == 'A' ? 'B' : 'A';

        var tampered = encrypted[..index] +
            replacement + encrypted[(index + 1)..];

        Assert.False(protector.TryUnprotect(
            id, tampered, out _));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid")]
    public void InvalidCiphertext_IsRejected(string? value)
    {
        Assert.False(CreateProtector().TryUnprotect(
            Guid.NewGuid(), value, out _));
    }

    [Fact]
    public void OversizedCiphertext_IsRejected()
    {
        Assert.False(CreateProtector().TryUnprotect(
            Guid.NewGuid(), new string('A', 2049), out _));
    }

    [Fact]
    public void EmptyIdentifier_CannotProtectToken()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateProtector().Protect(
                Guid.Empty, tokens.GenerateToken()));
    }

    [Fact]
    public void EmptyIdentifier_CannotUnprotectToken()
    {
        var protector = CreateProtector();

        var encrypted = protector.Protect(
            Guid.NewGuid(), tokens.GenerateToken());

        Assert.False(protector.TryUnprotect(
            Guid.Empty, encrypted, out _));
    }

    [Fact]
    public void InvalidToken_CannotBeProtected()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateProtector().Protect(
                Guid.NewGuid(), "invalid"));
    }

    private AccountRegistrationTokenProtector CreateProtector()
    {
        return new AccountRegistrationTokenProtector(
            new EphemeralDataProtectionProvider(),
            tokens);
    }
}
