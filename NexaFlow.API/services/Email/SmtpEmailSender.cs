using MailKit;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Email;

public sealed class SmtpEmailSender(
    IOptions<EmailOptions> emailOptions,
    ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private readonly EmailOptions options = emailOptions.Value;

    public async Task SendAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!options.Enabled)
        {
            throw new EmailDeliveryException();
        }

        using var timeout =
            CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);

        timeout.CancelAfter(
            TimeSpan.FromSeconds(options.TimeoutSeconds));

        var token = timeout.Token;

        try
        {
            var email = EmailMessageBuilder.Build(
                message,
                options);

            using var client = new SmtpClient();

            client.Timeout =
                options.TimeoutSeconds * 1000;

            var security =
                SmtpTransportSecurity.GetSecurityMode(
                    options.Port);

            await SmtpTransportSecurity.ConnectAsync(
                client,
                options.Host,
                options.Port,
                security,
                token);

            await client.AuthenticateAsync(
                options.Username,
                options.Password,
                token);

            var sendRequest = new SendRequest(email);

            await client.SendAsync(sendRequest, token);

            try
            {
                await client.DisconnectAsync(true, token);
            }
            catch (Exception)
            {
                logger.LogWarning(
                    "SMTP connection cleanup failed after sending.");
            }
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            logger.LogWarning(
                "Email delivery could not be confirmed.");

            throw new EmailDeliveryException();
        }
    }
}