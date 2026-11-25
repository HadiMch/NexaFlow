using MimeKit;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Tests.Unit.Email;

public sealed class EmailMessageBuilderTests
{
    [Fact]
    public void Message_ContainsConfiguredSender()
    {
        var email = EmailMessageBuilder.Build(
            CreateMessage(),
            CreateOptions());

        var sender = Assert.Single(email.From.Mailboxes);

        Assert.Equal("NexaFlow", sender.Name);
        Assert.Equal("sender@example.com", sender.Address);
    }

    [Fact]
    public void Message_ContainsOnlyIntendedRecipient()
    {
        var email = EmailMessageBuilder.Build(
            CreateMessage(),
            CreateOptions());

        var recipient = Assert.Single(email.To.Mailboxes);

        Assert.Equal(
            "recipient@example.com",
            recipient.Address);

        Assert.Empty(email.Cc);
        Assert.Empty(email.Bcc);
    }

    [Fact]
    public void Message_PreservesSubject()
    {
        var message = CreateMessage();

        var email = EmailMessageBuilder.Build(
            message,
            CreateOptions());

        Assert.Equal(message.Subject, email.Subject);
    }

    [Fact]
    public void PlainTextMessage_ContainsTextBody()
    {
        var message = CreateMessage();

        var email = EmailMessageBuilder.Build(
            message,
            CreateOptions());

        Assert.Equal(message.TextBody, email.TextBody);
        Assert.Null(email.HtmlBody);
    }

    [Fact]
    public void HtmlMessage_PreservesPlainTextAlternative()
    {
        var message = CreateMessage() with
        {
            HtmlBody = "<p>Verify your account.</p>"
        };

        var email = EmailMessageBuilder.Build(
            message,
            CreateOptions());

        Assert.Equal(message.TextBody, email.TextBody);
        Assert.Equal(message.HtmlBody, email.HtmlBody);

        var multipart = Assert.IsType<MultipartAlternative>(
            email.Body);

        Assert.Equal(2, multipart.Count);
    }

    [Fact]
    public void Message_DoesNotContainSmtpCredentials()
    {
        var options = CreateOptions();

        var email = EmailMessageBuilder.Build(
            CreateMessage(),
            options);

        using var stream = new MemoryStream();

        email.WriteTo(stream);

        var serialized = System.Text.Encoding.UTF8
            .GetString(stream.ToArray());

        Assert.DoesNotContain(options.Password, serialized);
        Assert.DoesNotContain(options.Username, serialized);
    }

    [Fact]
    public void InvalidSender_IsRejected()
    {
        var options = CreateOptions();

        options.FromAddress = "invalid-email";

        Assert.Throws<EmailDeliveryException>(
            () => EmailMessageBuilder.Build(
                CreateMessage(),
                options));
    }

    [Fact]
    public void MultipleRecipients_AreRejected()
    {
        var message = CreateMessage() with
        {
            ToAddress =
                "recipient@example.com, other@example.com"
        };

        Assert.Throws<EmailDeliveryException>(
            () => EmailMessageBuilder.Build(
                message,
                CreateOptions()));
    }

    [Fact]
    public void SubjectHeaderInjection_IsRejected()
    {
        var message = CreateMessage() with
        {
            Subject =
                "Verification\r\nBcc: other@example.com"
        };

        Assert.Throws<EmailDeliveryException>(
            () => EmailMessageBuilder.Build(
                message,
                CreateOptions()));
    }

    [Fact]
    public void UnicodeMessageContent_IsPreserved()
    {
        var message = CreateMessage() with
        {
            Subject = "NexaFlow – التحقق من الحساب",
            TextBody = "يرجى التحقق من حسابك."
        };

        var email = EmailMessageBuilder.Build(
            message,
            CreateOptions());

        Assert.Equal(message.Subject, email.Subject);
        Assert.Equal(message.TextBody, email.TextBody);
    }

    private static EmailOptions CreateOptions()
    {
        return new EmailOptions
        {
            Enabled = true,
            Host = "smtp.example.com",
            Port = 587,
            Username = "SyntheticSmtpUsername",
            Password = "SyntheticSmtpPassword",
            FromAddress = "sender@example.com",
            FromName = "NexaFlow",
            TimeoutSeconds = 30
        };
    }

    private static EmailMessage CreateMessage()
    {
        return new EmailMessage(
            "recipient@example.com",
            "NexaFlow account verification",
            "Verify your account.");
    }
}