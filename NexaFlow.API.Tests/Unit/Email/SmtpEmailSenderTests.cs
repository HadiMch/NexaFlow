using Microsoft.Extensions.Logging.Abstractions;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Tests.Unit.Email;

public sealed class SmtpEmailSenderTests
{
    [Fact]
    public async Task DisabledEmail_ThrowsDeliveryException()
    {
        var sender = CreateSender(enabled: false);

        var exception =
            await Assert.ThrowsAsync<EmailDeliveryException>(
                () => sender.SendAsync(CreateMessage()));

        Assert.Equal(
            "Unable to deliver the email message.",
            exception.Message);
    }

    [Fact]
    public async Task CanceledRequest_PropagatesCancellation()
    {
        var sender = CreateSender();

        using var cancellation =
            new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => sender.SendAsync(
                CreateMessage(),
                cancellation.Token));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid-email")]
    [InlineData("recipient@example.com\r\nBcc: other@example.com")]
    public async Task InvalidRecipient_IsRejected(string recipient)
    {
        var sender = CreateSender();

        var message = CreateMessage() with
        {
            ToAddress = recipient
        };

        await Assert.ThrowsAsync<EmailDeliveryException>(
            () => sender.SendAsync(message));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("Subject\r\nBcc: other@example.com")]
    public async Task InvalidSubject_IsRejected(string subject)
    {
        var sender = CreateSender();

        var message = CreateMessage() with
        {
            Subject = subject
        };

        await Assert.ThrowsAsync<EmailDeliveryException>(
            () => sender.SendAsync(message));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task EmptyTextBody_IsRejected(string body)
    {
        var sender = CreateSender();

        var message = CreateMessage() with
        {
            TextBody = body
        };

        await Assert.ThrowsAsync<EmailDeliveryException>(
            () => sender.SendAsync(message));
    }

    [Theory]
    [InlineData(25)]
    [InlineData(2525)]
    public async Task UnsupportedPort_IsRejected(int port)
    {
        var sender = CreateSender(port: port);

        await Assert.ThrowsAsync<EmailDeliveryException>(
            () => sender.SendAsync(CreateMessage()));
    }

    [Fact]
    public async Task DeliveryFailure_DoesNotExposeSensitiveData()
    {
        var sender = CreateSender(port: 25);

        var message = CreateMessage() with
        {
            TextBody = "SensitiveVerificationToken123"
        };

        var exception =
            await Assert.ThrowsAsync<EmailDeliveryException>(
                () => sender.SendAsync(message));

        Assert.DoesNotContain(
            "TestOnlyCredential",
            exception.ToString());

        Assert.DoesNotContain(
            "SensitiveVerificationToken123",
            exception.ToString());

        Assert.DoesNotContain(
            message.ToAddress,
            exception.ToString());

        Assert.Null(exception.InnerException);
    }

    private static SmtpEmailSender CreateSender(
        bool enabled = true,
        int port = 587)
    {
        var options = new EmailOptions
        {
            Enabled = enabled,
            Host = "smtp.example.invalid",
            Port = port,
            Username = "sender@example.com",
            Password = "TestOnlyCredential",
            FromAddress = "sender@example.com",
            FromName = "NexaFlow",
            TimeoutSeconds = 5
        };

        return new SmtpEmailSender(
            Microsoft.Extensions.Options.Options.Create(options),
            NullLogger<SmtpEmailSender>.Instance);
    }

    private static EmailMessage CreateMessage()
    {
        return new EmailMessage(
            "recipient@example.com",
            "NexaFlow security notification",
            "This is a synthetic test message.");
    }
}