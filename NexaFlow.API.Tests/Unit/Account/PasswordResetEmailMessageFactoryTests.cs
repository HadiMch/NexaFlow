using System.Net;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed partial class PasswordResetEmailMessageFactoryTests
{
    private const string Recipient = "recovery@example.com";
    private const string Token = "SyntheticRecoveryToken+123/=";

    [Fact]
    public void Message_UsesExpectedRecipientAndSubject()
    {
        var message = CreateFactory().Create(
            Recipient,
            Guid.NewGuid(),
            Token);

        Assert.Equal(Recipient, message.ToAddress);
        Assert.Equal(
            "NexaFlow - Reset your password",
            message.Subject);
    }

    [Fact]
    public void Message_ContainsPlainTextAndHtml()
    {
        var message = CreateFactory().Create(
            Recipient,
            Guid.NewGuid(),
            Token);

        Assert.Contains("NexaFlow", message.TextBody);
        Assert.NotNull(message.HtmlBody);
        Assert.Contains("Reset your password", message.HtmlBody!);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(15)]
    [InlineData(30)]
    public void Message_ContainsConfiguredExpiration(int minutes)
    {
        var message = CreateFactory(minutes).Create(
            Recipient,
            Guid.NewGuid(),
            Token);

        Assert.Contains($"{minutes} minutes", message.TextBody);
        Assert.Contains($"{minutes} minutes", message.HtmlBody!);
    }

    [Fact]
    public void Message_ContainsSecurityInstructions()
    {
        var message = CreateFactory().Create(
            Recipient,
            Guid.NewGuid(),
            Token);

        Assert.Contains(
            "can only be used once",
            message.TextBody);

        Assert.Contains(
            "remain unchanged",
            message.TextBody);

        Assert.Contains(
            "safely ignore",
            message.TextBody);

        Assert.Contains(
            "Never share",
            message.TextBody);
    }

    [Fact]
    public void HtmlLink_MatchesPlainTextLink()
    {
        var message = CreateFactory().Create(
            Recipient,
            Guid.NewGuid(),
            Token);

        var link = message.TextBody
            .Split('\n')
            .Select(line => line.Trim())
            .Single(line => line.StartsWith(
                "https://",
                StringComparison.Ordinal));

        var decodedHtml = WebUtility.HtmlDecode(
            message.HtmlBody!);

        Assert.Contains($"href=\"{link}\"", decodedHtml);

        var uri = new Uri(link);

        Assert.Empty(uri.Query);
        Assert.Equal("/account/reset-password", uri.AbsolutePath);
    }

    private static PasswordResetEmailMessageFactory CreateFactory(
        int minutes = 15)
    {
        var options =
            Microsoft.Extensions.Options.Options.Create(
                new AccountSecurityOptions
                {
                    FrontendBaseUrl = "https://localhost:5173",
                    PasswordResetExpirationMinutes = minutes
                });

        return new PasswordResetEmailMessageFactory(
            new AccountVerificationLinkBuilder(options),
            options);
    }
}
