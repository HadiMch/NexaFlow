using MailKit.Net.Smtp;
using MailKit.Security;
using NexaFlow.API.Services.Email;
using NexaFlow.API.Tests.Helpers.Email;

namespace NexaFlow.API.Tests.Unit.Email;

public sealed class SmtpStartTlsEnforcementTests
{
    [Fact]
    public async Task ServerWithoutStartTls_IsRejected()
    {
        await using var server = new LocalSmtpTestServer();

        using var client = new SmtpClient();

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(10));

        await Assert.ThrowsAsync<NotSupportedException>(
            () => SmtpTransportSecurity.ConnectAsync(
                client,
                "127.0.0.1",
                server.Port,
                SecureSocketOptions.StartTls,
                timeout.Token));

        Assert.False(client.IsConnected);
        Assert.False(client.IsSecure);

        Assert.Contains(
            server.Commands,
            command => command.StartsWith(
                "EHLO ",
                StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ServerWithoutStartTls_NeverReceivesCredentials()
    {
        await using var server = new LocalSmtpTestServer();

        using var client = new SmtpClient();

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(10));

        await Assert.ThrowsAsync<NotSupportedException>(
            () => SmtpTransportSecurity.ConnectAsync(
                client,
                "127.0.0.1",
                server.Port,
                SecureSocketOptions.StartTls,
                timeout.Token));

        Assert.DoesNotContain(
            server.Commands,
            command => command.StartsWith(
                "AUTH",
                StringComparison.OrdinalIgnoreCase));

        Assert.DoesNotContain(
            server.Commands,
            command => command.StartsWith(
                "MAIL FROM",
                StringComparison.OrdinalIgnoreCase));

        Assert.DoesNotContain(
            server.Commands,
            command => command.Equals(
                "DATA",
                StringComparison.OrdinalIgnoreCase));
    }
}