using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Services.Workspaces;

namespace NexaFlow.API.Tests.Unit.Workspaces;

public sealed class WorkspaceInvitationMessageTests
{
    private readonly WorkspaceInvitationTokenService tokens =
        new(new AccountVerificationTokenService());

    private WorkspaceInvitationMessageFactory CreateFactory()
    {
        var links = new WorkspaceInvitationLinkBuilder(
            Microsoft.Extensions.Options.Options.Create(new AccountSecurityOptions
            {
                FrontendBaseUrl = "https://localhost:5173"
            }),
            tokens);

        return new WorkspaceInvitationMessageFactory(links);
    }

    [Fact]
    public void ValidInvitation_ProducesEmail()
    {
        var token = tokens.GenerateToken();

        var message = CreateFactory().Create(
            "recipient@example.com",
            "Example Workspace",
            Guid.NewGuid(),
            token,
            DateTime.UtcNow.AddHours(24));

        Assert.Equal("recipient@example.com", message.ToAddress);
        Assert.Equal("NexaFlow - Workspace invitation", message.Subject);

        Assert.Contains("Example Workspace", message.TextBody);
        Assert.Contains(token, message.TextBody);
        Assert.Contains("accept or decline", message.TextBody);
        Assert.NotNull(message.HtmlBody);
        Assert.Contains(token, message.HtmlBody);
    }

    [Fact]
    public void WorkspaceName_IsHtmlEncoded()
    {
        const string workspaceName =
            "<script>alert('test')</script>";

        var message = CreateFactory().Create(
            "recipient@example.com",
            workspaceName,
            Guid.NewGuid(),
            tokens.GenerateToken(),
            DateTime.UtcNow.AddHours(24));

        Assert.DoesNotContain("<script>", message.HtmlBody!);
        Assert.Contains("&lt;script&gt;", message.HtmlBody!);
        Assert.Contains(workspaceName, message.TextBody);
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("Display Name <recipient@example.com>")]
    [InlineData("recipient@example.com\r\nBcc: other@example.com")]
    public void InvalidRecipient_IsRejected(string recipient)
    {
        Assert.Throws<ArgumentException>(() =>
            CreateFactory().Create(
                recipient,
                "Workspace",
                Guid.NewGuid(),
                tokens.GenerateToken(),
                DateTime.UtcNow.AddHours(24)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("Workspace\r\nInjected")]
    public void InvalidWorkspaceName_IsRejected(string name)
    {
        Assert.Throws<ArgumentException>(() =>
            CreateFactory().Create(
                "recipient@example.com",
                name,
                Guid.NewGuid(),
                tokens.GenerateToken(),
                DateTime.UtcNow.AddHours(24)));
    }

    [Fact]
    public void OversizedWorkspaceName_IsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateFactory().Create(
                "recipient@example.com",
                new string('A', 121),
                Guid.NewGuid(),
                tokens.GenerateToken(),
                DateTime.UtcNow.AddHours(24)));
    }

    [Fact]
    public void Expiration_IsDisplayedInUtc()
    {
        var expiration = new DateTime(
            2026, 12, 1, 14, 30, 0, DateTimeKind.Utc);

        var message = CreateFactory().Create(
            "recipient@example.com",
            "Workspace",
            Guid.NewGuid(),
            tokens.GenerateToken(),
            expiration);

        Assert.Contains("2026-12-01 14:30 UTC", message.TextBody);
        Assert.Contains("2026-12-01 14:30 UTC", message.HtmlBody!);
    }
}
