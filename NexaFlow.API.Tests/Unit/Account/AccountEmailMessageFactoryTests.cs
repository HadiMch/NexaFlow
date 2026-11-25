using System.Text.Encodings.Web;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

public sealed class AccountEmailMessageFactoryTests
{
    [Fact]
    public void VerificationEmail_UsesIntendedRecipient()
    {
        var factory = CreateFactory();

        var message = factory.CreateEmailChangeVerification(
            "recipient@example.com",
            Guid.NewGuid(),
            "verification-token");

        Assert.Equal(
            "recipient@example.com",
            message.ToAddress);
    }

    [Fact]
    public void VerificationEmail_UsesExpectedSubject()
    {
        var factory = CreateFactory();

        var message = factory.CreateEmailChangeVerification(
            "recipient@example.com",
            Guid.NewGuid(),
            "verification-token");

        Assert.Equal(
            "NexaFlow - Confirm your new email address",
            message.Subject);
    }

    [Fact]
    public void VerificationEmail_ContainsBothBodyFormats()
    {
        var factory = CreateFactory();

        var message = factory.CreateEmailChangeVerification(
            "recipient@example.com",
            Guid.NewGuid(),
            "verification-token");

        Assert.False(
            string.IsNullOrWhiteSpace(message.TextBody));

        Assert.False(
            string.IsNullOrWhiteSpace(message.HtmlBody));
    }

    [Fact]
    public void PlainTextBody_ContainsVerificationLink()
    {
        var factory = CreateFactory();
        var builder = CreateLinkBuilder();

        var requestId = Guid.NewGuid();
        const string token = "verification-token";

        var expectedLink = builder.BuildEmailChangeLink(
            requestId,
            token);

        var message = factory.CreateEmailChangeVerification(
            "recipient@example.com",
            requestId,
            token);

        Assert.Contains(expectedLink, message.TextBody);
    }

    [Fact]
    public void HtmlBody_ContainsEncodedVerificationLink()
    {
        var factory = CreateFactory();
        var builder = CreateLinkBuilder();

        var requestId = Guid.NewGuid();
        const string token = "verification-token";

        var link = builder.BuildEmailChangeLink(
            requestId,
            token);

        var expectedLink =
            HtmlEncoder.Default.Encode(link);

        var message = factory.CreateEmailChangeVerification(
            "recipient@example.com",
            requestId,
            token);

        Assert.Contains(
            $"href=\"{expectedLink}\"",
            message.HtmlBody!);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(30)]
    [InlineData(60)]
    public void Email_ContainsConfiguredExpiration(
        int minutes)
    {
        var factory = CreateFactory(minutes);

        var message = factory.CreateEmailChangeVerification(
            "recipient@example.com",
            Guid.NewGuid(),
            "verification-token");

        Assert.Contains(
            $"{minutes} minutes",
            message.TextBody);

        Assert.Contains(
            $"{minutes} minutes",
            message.HtmlBody!);
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid-email")]
    [InlineData("first@example.com, second@example.com")]
    [InlineData("recipient@example.com\r\nBcc: other@example.com")]
    public void InvalidRecipient_IsRejected(string recipient)
    {
        var factory = CreateFactory();

        Assert.Throws<ArgumentException>(
            () => factory.CreateEmailChangeVerification(
                recipient,
                Guid.NewGuid(),
                "verification-token"));
    }

    [Fact]
    public void Email_ContainsUnrequestedChangeInstructions()
    {
        var factory = CreateFactory();

        var message = factory.CreateEmailChangeVerification(
            "recipient@example.com",
            Guid.NewGuid(),
            "verification-token");

        Assert.Contains(
            "ignore this email",
            message.TextBody);

        Assert.Contains(
            "ignore this email",
            message.HtmlBody!);
    }

    private static AccountEmailMessageFactory CreateFactory(
        int expirationMinutes = 30)
    {
        var options = CreateOptions(expirationMinutes);

        return new AccountEmailMessageFactory(
            new AccountVerificationLinkBuilder(options),
            options);
    }

    private static AccountVerificationLinkBuilder
        CreateLinkBuilder()
    {
        return new AccountVerificationLinkBuilder(
            CreateOptions(30));
    }

    private static Microsoft.Extensions.Options.IOptions<
        AccountSecurityOptions> CreateOptions(int minutes)
    {
        return Microsoft.Extensions.Options.Options.Create(
            new AccountSecurityOptions
            {
                FrontendBaseUrl = "https://localhost:5173",
                EmailChangeExpirationMinutes = minutes
            });
    }
}