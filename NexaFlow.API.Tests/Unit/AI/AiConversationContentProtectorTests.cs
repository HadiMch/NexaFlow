using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class AiConversationContentProtectorTests
{
    private readonly AiConversationContentProtector protector =
        new(new EphemeralDataProtectionProvider());

    private readonly AiConversationScope scope =
        new("account-a", Guid.NewGuid());

    private readonly Guid conversationId = Guid.NewGuid();
    private readonly Guid messageId = Guid.NewGuid();

    [Fact]
    public void Protect_RoundTripsConfidentialContent()
    {
        const string content =
            "Confidential customer and inventory information.";

        var encrypted = protector.Protect(
            scope, conversationId, messageId, content);

        Assert.NotEqual(content, encrypted);
        Assert.DoesNotContain(content, encrypted);

        Assert.Equal(
            content,
            protector.Unprotect(
                scope, conversationId, messageId, encrypted));
    }

    [Fact]
    public void Protect_ProducesDifferentCiphertexts()
    {
        var first = protector.Protect(
            scope, conversationId, messageId, "Private");

        var second = protector.Protect(
            scope, conversationId, messageId, "Private");

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Unprotect_RejectsAnotherAccount()
    {
        var encrypted = protector.Protect(
            scope, conversationId, messageId, "Private");

        var foreign = scope with { UserId = "account-b" };

        Assert.Throws<CryptographicException>(() =>
            protector.Unprotect(
                foreign, conversationId, messageId, encrypted));
    }

    [Fact]
    public void Unprotect_RejectsAnotherWorkspace()
    {
        var encrypted = protector.Protect(
            scope, conversationId, messageId, "Private");

        var foreign = scope with { WorkspaceId = Guid.NewGuid() };

        Assert.Throws<CryptographicException>(() =>
            protector.Unprotect(
                foreign, conversationId, messageId, encrypted));
    }

    [Fact]
    public void Unprotect_RejectsAnotherConversation()
    {
        var encrypted = protector.Protect(
            scope, conversationId, messageId, "Private");

        Assert.Throws<CryptographicException>(() =>
            protector.Unprotect(
                scope, Guid.NewGuid(), messageId, encrypted));
    }

    [Fact]
    public void Unprotect_RejectsAnotherMessage()
    {
        var encrypted = protector.Protect(
            scope, conversationId, messageId, "Private");

        Assert.Throws<CryptographicException>(() =>
            protector.Unprotect(
                scope, conversationId, Guid.NewGuid(), encrypted));
    }

    [Fact]
    public void Unprotect_RejectsInvalidCiphertext()
    {
        Assert.Throws<CryptographicException>(() =>
            protector.Unprotect(
                scope,
                conversationId,
                messageId,
                "not-valid-ciphertext"));
    }
}
