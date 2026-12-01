using Microsoft.AspNetCore.DataProtection;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceInvitationTokenProtectionTests
{
    private readonly WorkspaceInvitationTokenService tokens =
        new(new AccountVerificationTokenService());

    private readonly IDataProtectionProvider provider =
        new EphemeralDataProtectionProvider();

    private WorkspaceInvitationTokenProtector CreateProtector()
    {
        return new WorkspaceInvitationTokenProtector(
            provider, tokens);
    }

    [Fact]
    public void ProtectedToken_CanBeRecovered()
    {
        var id = Guid.NewGuid();
        var token = tokens.GenerateToken();
        var protector = CreateProtector();

        var encrypted = protector.Protect(id, token);

        Assert.True(protector.TryUnprotect(
            id, encrypted, out var recovered));

        Assert.Equal(token, recovered);
    }

    [Fact]
    public void ProtectedToken_DoesNotContainPlaintext()
    {
        var token = tokens.GenerateToken();

        var encrypted = CreateProtector().Protect(
            Guid.NewGuid(), token);

        Assert.NotEqual(token, encrypted);
        Assert.DoesNotContain(token, encrypted);
    }

    [Fact]
    public void RepeatedProtection_ProducesDifferentCiphertext()
    {
        var id = Guid.NewGuid();
        var token = tokens.GenerateToken();
        var protector = CreateProtector();

        Assert.NotEqual(
            protector.Protect(id, token),
            protector.Protect(id, token));
    }

    [Fact]
    public void DifferentInvitation_CannotRecoverToken()
    {
        var protector = CreateProtector();

        var encrypted = protector.Protect(
            Guid.NewGuid(), tokens.GenerateToken());

        Assert.False(protector.TryUnprotect(
            Guid.NewGuid(), encrypted, out var recovered));

        Assert.Empty(recovered);
    }

    [Fact]
    public void IndependentProtector_WithSameProvider_CanRecover()
    {
        var id = Guid.NewGuid();
        var token = tokens.GenerateToken();

        var encrypted = CreateProtector().Protect(id, token);

        Assert.True(CreateProtector().TryUnprotect(
            id, encrypted, out var recovered));

        Assert.Equal(token, recovered);
    }

    [Fact]
    public void DifferentProtectionProvider_CannotRecoverToken()
    {
        var id = Guid.NewGuid();

        var encrypted = CreateProtector().Protect(
            id, tokens.GenerateToken());

        var unrelated = new WorkspaceInvitationTokenProtector(
            new EphemeralDataProtectionProvider(), tokens);

        Assert.False(unrelated.TryUnprotect(
            id, encrypted, out var recovered));

        Assert.Empty(recovered);
    }

    [Fact]
    public void EmptyIdentifier_CannotProtectToken()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateProtector().Protect(
                Guid.Empty, tokens.GenerateToken()));
    }

    [Fact]
    public void InvalidToken_CannotBeProtected()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateProtector().Protect(
                Guid.NewGuid(), "invalid"));
    }
}
