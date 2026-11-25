using MailKit.Net.Smtp;
using MailKit.Security;

namespace NexaFlow.API.Services.Email;

internal static class SmtpTransportSecurity
{
    public static SecureSocketOptions GetSecurityMode(int port)
    {
        return port switch
        {
            465 => SecureSocketOptions.SslOnConnect,
            587 => SecureSocketOptions.StartTls,
            _ => throw new EmailDeliveryException()
        };
    }

    public static async Task ConnectAsync(
        SmtpClient client,
        string host,
        int port,
        SecureSocketOptions security,
        CancellationToken cancellationToken)
    {
        if (security is not (
            SecureSocketOptions.SslOnConnect or
            SecureSocketOptions.StartTls))
        {
            throw new EmailDeliveryException();
        }

        await client.ConnectAsync(
            host,
            port,
            security,
            cancellationToken);

        if (!client.IsSecure)
        {
            throw new EmailDeliveryException();
        }
    }
}