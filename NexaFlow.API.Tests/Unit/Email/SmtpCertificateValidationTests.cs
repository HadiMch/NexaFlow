using System.Net.Security;
using MailKit.Net.Smtp;
using MailKit.Security;
using NexaFlow.API.Services.Email;
using NexaFlow.API.Tests.Helpers.Email;

namespace NexaFlow.API.Tests.Unit.Email;

public sealed class SmtpCertificateValidationTests
{
    [Fact]
    public async Task UntrustedCertificate_IsRejected()
    {
        await using var server =
            new LocalTlsSmtpTestServer();

        using var client = new SmtpClient();

        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(10));

        await Assert.ThrowsAsync<SslHandshakeException>(
            () => SmtpTransportSecurity.ConnectAsync(
                client,
                "127.0.0.1",
                server.Port,
                SecureSocketOptions.SslOnConnect,
                timeout.Token));

        Assert.False(client.IsConnected);
        Assert.False(client.IsSecure);
    }

    [Fact]
    public async Task UntrustedCertificate_ReachesValidationAndIsRejected()
    {
        await using var server =
            new LocalTlsSmtpTestServer();

        using var client = new SmtpClient();

        using var timeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(10));

        var validationInvoked = false;
        string? receivedThumbprint = null;
        var certificateErrors = SslPolicyErrors.None;

        client.ServerCertificateValidationCallback =
            (_, certificate, _, errors) =>
            {
                validationInvoked = true;
                receivedThumbprint =
                    certificate?.GetCertHashString();

                certificateErrors = errors;

                return errors == SslPolicyErrors.None;
            };

        await Assert.ThrowsAsync<SslHandshakeException>(
            () => SmtpTransportSecurity.ConnectAsync(
                client,
                "127.0.0.1",
                server.Port,
                SecureSocketOptions.SslOnConnect,
                timeout.Token));

        Assert.True(validationInvoked);

        Assert.Equal(
            server.CertificateThumbprint,
            receivedThumbprint);

        Assert.True(
            certificateErrors.HasFlag(
                SslPolicyErrors.RemoteCertificateChainErrors));

        Assert.False(client.IsConnected);
        Assert.False(client.IsSecure);
    }
}