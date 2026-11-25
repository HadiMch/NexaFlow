using MailKit.Net.Smtp;
using MailKit.Security;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Tests.Unit.Email;

public sealed class SmtpTransportSecurityTests
{
    [Theory]
    [InlineData(465, SecureSocketOptions.SslOnConnect)]
    [InlineData(587, SecureSocketOptions.StartTls)]
    public void SupportedPort_RequiresEncryptedTransport(
        int port,
        SecureSocketOptions expected)
    {
        Assert.Equal(
            expected,
            SmtpTransportSecurity.GetSecurityMode(port));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(25)]
    [InlineData(80)]
    [InlineData(443)]
    [InlineData(2525)]
    [InlineData(65536)]
    public void UnsupportedPort_IsRejected(int port)
    {
        Assert.Throws<EmailDeliveryException>(
            () => SmtpTransportSecurity.GetSecurityMode(port));
    }

    [Theory]
    [InlineData(SecureSocketOptions.None)]
    [InlineData(SecureSocketOptions.Auto)]
    [InlineData(SecureSocketOptions.StartTlsWhenAvailable)]
    public async Task InsecureTransportMode_IsRejected(
        SecureSocketOptions security)
    {
        using var client = new SmtpClient();

        await Assert.ThrowsAsync<EmailDeliveryException>(
            () => SmtpTransportSecurity.ConnectAsync(
                client,
                "smtp.example.invalid",
                587,
                security,
                CancellationToken.None));

        Assert.False(client.IsConnected);
        Assert.False(client.IsSecure);
    }
}