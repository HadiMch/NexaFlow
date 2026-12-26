using System.Net;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountRegistrationEmailMessageFactoryTests
{
    private const string Recipient = "registration@example.com";

    private static readonly DateTime Expiration =
        new(2030, 1, 1, 12, 30, 0, DateTimeKind.Utc);

    private readonly AccountRegistrationTokenService tokens =
        new(new AccountVerificationTokenService());

    private AccountRegistrationEmailMessageFactory CreateFactory()
    {
        var options = Microsoft.Extensions.Options.Options.Create(
            new AccountSecurityOptions
            {
                FrontendBaseUrl = "https://localhost:5173"
            });

        return new AccountRegistrationEmailMessageFactory(
            new AccountVerificationLinkBuilder(options),
            tokens);
    }

    [Fact]
    public void Message_UsesExpectedRecipientAndSubject()
    {
        var message = CreateFactory().Create(
            Recipient, Guid.NewGuid(),
            tokens.GenerateToken(), Expiration);

        Assert.Equal(Recipient, message.ToAddress);
        Assert.Equal(
            "NexaFlow - Verify your email address",
            message.Subject);

        Assert.NotNull(message.HtmlBody);
        Assert.Contains("Verify your email address", message.HtmlBody);
        Assert.Contains("NexaFlow", message.TextBody);
    }

    [Fact]
    public void Message_UsesActualPersistedExpiration()
    {
        var message = CreateFactory().Create(
            Recipient, Guid.NewGuid(),
            tokens.GenerateToken(), Expiration);

        Assert.Contains(
            "2030-01-01 12:30:00 UTC",
            message.TextBody);

        Assert.Contains(
            "2030-01-01 12:30:00 UTC",
            message.HtmlBody!);
    }

    [Fact]
    public void Message_ContainsSecurityInstructions()
    {
        var message = CreateFactory().Create(
            Recipient, Guid.NewGuid(),
            tokens.GenerateToken(), Expiration);

        Assert.Contains("can only be used once", message.TextBody);
        Assert.Contains("safely ignore", message.TextBody);
        Assert.Contains("Never share", message.TextBody);
    }

    [Fact]
    public void Link_UsesTrustedOriginAndFragment()
    {
        var id = Guid.NewGuid();
        var token = tokens.GenerateToken();

        var message = CreateFactory().Create(
            Recipient, id, token, Expiration);

        var link = message.TextBody.Split('\n')
            .Select(line => line.Trim())
            .Single(line => line.StartsWith(
                "https://", StringComparison.Ordinal));

        var uri = new Uri(link);

        Assert.Equal("https", uri.Scheme);
        Assert.Equal("localhost", uri.Host);
        Assert.Equal(5173, uri.Port);
        Assert.Equal("/account/verify-registration", uri.AbsolutePath);
        Assert.Empty(uri.Query);

        var parameters = QueryHelpers.ParseQuery(
            uri.Fragment.TrimStart('#'));

        Assert.Equal(2, parameters.Count);
        Assert.Equal(id.ToString("D"),
            parameters["requestId"].ToString());

        Assert.Equal(token, Encoding.UTF8.GetString(
            WebEncoders.Base64UrlDecode(
                parameters["token"].ToString())));

        Assert.Contains(
            $"href=\"{link}\"",
            WebUtility.HtmlDecode(message.HtmlBody!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invalid-email")]
    [InlineData("user@example.com\r\nBcc: attacker@example.com")]
    public void InvalidRecipient_IsRejected(string? recipient)
    {
        Assert.Throws<ArgumentException>(() =>
            CreateFactory().Create(
                recipient!, Guid.NewGuid(),
                tokens.GenerateToken(), Expiration));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invalid-token")]
    [InlineData("token\r\n")]
    public void InvalidToken_IsRejected(string? token)
    {
        Assert.Throws<ArgumentException>(() =>
            CreateFactory().Create(
                Recipient, Guid.NewGuid(),
                token!, Expiration));
    }

    [Fact]
    public void EmptyRegistrationId_IsRejected()
    {
        Assert.Throws<ArgumentException>(() =>
            CreateFactory().Create(
                Recipient, Guid.Empty,
                tokens.GenerateToken(), Expiration));
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void NonUtcExpiration_IsRejected(DateTimeKind kind)
    {
        Assert.Throws<ArgumentException>(() =>
            CreateFactory().Create(
                Recipient, Guid.NewGuid(),
                tokens.GenerateToken(),
                DateTime.SpecifyKind(Expiration, kind)));
    }
}
