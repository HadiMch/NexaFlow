using Microsoft.AspNetCore.DataProtection;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceInvitationTokenProtectionSecurityTests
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

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid")]
    [InlineData("%%%")]
    public void InvalidCiphertext_IsRejected(string? value)
    {
        Assert.False(CreateProtector().TryUnprotect(
            Guid.NewGuid(), value, out var recovered));

        Assert.Empty(recovered);
    }

    [Fact]
    public void OversizedCiphertext_IsRejected()
    {
        var value = new string('A', 2049);

        Assert.False(CreateProtector().TryUnprotect(
            Guid.NewGuid(), value, out var recovered));

        Assert.Empty(recovered);
    }

    [Fact]
    public void TamperedCiphertext_IsRejected()
    {
        var id = Guid.NewGuid();
        var protector = CreateProtector();

        var encrypted = protector.Protect(
            id, tokens.GenerateToken());

        var index = encrypted.Length / 2;

        var modified = encrypted[..index] +
            (encrypted[index] == 'A' ? "B" : "A") +
            encrypted[(index + 1)..];

        Assert.False(protector.TryUnprotect(
            id, modified, out var recovered));

        Assert.Empty(recovered);
    }

    [Fact]
    public void EmptyIdentifier_CannotRecoverToken()
    {
        var protector = CreateProtector();

        var encrypted = protector.Protect(
            Guid.NewGuid(), tokens.GenerateToken());

        Assert.False(protector.TryUnprotect(
            Guid.Empty, encrypted, out var recovered));

        Assert.Empty(recovered);
    }

    [Fact]
    public void PlaintextToken_CannotBeUnprotected()
    {
        Assert.False(CreateProtector().TryUnprotect(
            Guid.NewGuid(),
            tokens.GenerateToken(),
            out var recovered));

        Assert.Empty(recovered);
    }

    [Fact]
    public void DifferentPurpose_CannotRecoverToken()
    {
        var id = Guid.NewGuid();

        var unrelated = provider.CreateProtector(
            "NexaFlow.UnrelatedPurpose",
            id.ToString("N"));

        var encrypted = unrelated.Protect(
            tokens.GenerateToken());

        Assert.False(CreateProtector().TryUnprotect(
            id, encrypted, out var recovered));

        Assert.Empty(recovered);
    }
}
