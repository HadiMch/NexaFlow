using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Unit.AI;

public sealed class AiConversationTitleProtectorTests
{
    private readonly AiConversationTitleProtector protector =
        new(new EphemeralDataProtectionProvider());

    private readonly AiConversationScope scope =
        new("account-a", Guid.NewGuid());

    private readonly Guid conversationId = Guid.NewGuid();

    [Fact]
    public void EncryptedTitle_RoundTrips()
    {
        const string title = "Confidential financial analysis";

        var encrypted = protector.Protect(
            scope, conversationId, title);

        Assert.DoesNotContain(title, encrypted);

        Assert.Equal(title, protector.Unprotect(
            scope, conversationId, encrypted));
    }

    [Fact]
    public void EncryptedTitle_RejectsForeignAccount()
    {
        var encrypted = protector.Protect(
            scope, conversationId, "Private title");

        Assert.Throws<CryptographicException>(() =>
            protector.Unprotect(
                scope with { UserId = "account-b" },
                conversationId,
                encrypted));
    }

    [Fact]
    public void EncryptedTitle_RejectsForeignWorkspace()
    {
        var encrypted = protector.Protect(
            scope, conversationId, "Private title");

        Assert.Throws<CryptographicException>(() =>
            protector.Unprotect(
                scope with { WorkspaceId = Guid.NewGuid() },
                conversationId,
                encrypted));
    }

    [Fact]
    public void EncryptedTitle_RejectsForeignConversation()
    {
        var encrypted = protector.Protect(
            scope, conversationId, "Private title");

        Assert.Throws<CryptographicException>(() =>
            protector.Unprotect(
                scope, Guid.NewGuid(), encrypted));
    }

    [Fact]
    public void EncryptedTitle_RejectsEmptyTitle()
    {
        Assert.Throws<ArgumentException>(() =>
            protector.Protect(scope, conversationId, " "));
    }

    [Fact]
    public void EncryptedTitle_FitsStorageLimit()
    {
        var title = new string('\u4E2D', 160);

        var encrypted = protector.Protect(
            scope, conversationId, title);

        Assert.InRange(encrypted.Length, 1, 2048);

        Assert.Equal(title, protector.Unprotect(
            scope, conversationId, encrypted));
    }
}
