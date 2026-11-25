using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Email;
using NexaFlow.API.Tests.Helpers.Email;

namespace NexaFlow.API.Tests.Unit.Email;

public sealed class SmtpEncryptedDeliveryTests
{
    [Fact]
    public async Task EncryptedSmtp_DeliversExpectedMessage()
    {
        await using var server =
            new AuthenticatedTlsSmtpTestServer();

        using var client = new SmtpClient();

        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(15));

        var token = timeout.Token;

        // Trust only the ephemeral certificate belonging
        // to this specific test server.
        client.ServerCertificateValidationCallback =
            (_, certificate, _, errors) =>
            {
                if (certificate is null)
                {
                    return false;
                }

                if ((errors &
                    SslPolicyErrors.RemoteCertificateNameMismatch)
                    != SslPolicyErrors.None)
                {
                    return false;
                }

                return string.Equals(
                    certificate.GetCertHashString(),
                    server.CertificateThumbprint,
                    StringComparison.OrdinalIgnoreCase);
            };

        await SmtpTransportSecurity.ConnectAsync(
            client,
            "127.0.0.1",
            server.Port,
            SecureSocketOptions.SslOnConnect,
            token);

        Assert.True(client.IsConnected);
        Assert.True(client.IsSecure);

        await client.AuthenticateAsync(
            "test-user",
            "test-password",
            token);

        Assert.True(client.IsAuthenticated);

        var options = new EmailOptions
        {
            FromAddress = "sender@example.com",
            FromName = "NexaFlow"
        };

        var message = new EmailMessage(
            "recipient@example.com",
            "NexaFlow secure delivery test",
            "Your account verification message.",
            "<p>Your account verification message.</p>");

        var email = EmailMessageBuilder.Build(
            message,
            options);

        await client.SendAsync(
            new SendRequest(email),
            token);

        await client.DisconnectAsync(true, token);

        Assert.True(server.Encrypted);
        Assert.True(server.Authenticated);

        Assert.NotNull(server.ReceivedMessage);

        using var stream = new MemoryStream(
            Encoding.ASCII.GetBytes(
                server.ReceivedMessage!));

        var received = MimeMessage.Load(stream);

        Assert.Equal(
            message.Subject,
            received.Subject);

        Assert.Equal(
            "sender@example.com",
            Assert.Single(received.From.Mailboxes).Address);

        Assert.Equal(
            message.ToAddress,
            Assert.Single(received.To.Mailboxes).Address);

        Assert.Contains(
            message.TextBody,
            received.TextBody!);

        Assert.Contains(
            message.HtmlBody!,
            received.HtmlBody!);

        Assert.Empty(received.Cc);
        Assert.Empty(received.Bcc);

        Assert.DoesNotContain(
            "test-password",
            server.ReceivedMessage!);

        Assert.Contains("AUTH", server.Commands);
        Assert.Contains("DATA", server.Commands);
        Assert.Contains("QUIT", server.Commands);
    }
}