using MimeKit;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.Email;

internal static class EmailMessageBuilder
{
    public static MimeMessage Build(
        EmailMessage message,
        EmailOptions options)
    {
        if (!EmailAddressValidator.IsValid(message.ToAddress) ||
            !EmailAddressValidator.IsValid(options.FromAddress) ||
            string.IsNullOrWhiteSpace(message.Subject) ||
            message.Subject.Any(char.IsControl) ||
            string.IsNullOrWhiteSpace(message.TextBody))
        {
            throw new EmailDeliveryException();
        }

        var email = new MimeMessage();

        email.From.Add(
            new MailboxAddress(
                options.FromName,
                options.FromAddress));

        email.To.Add(
            MailboxAddress.Parse(message.ToAddress));

        email.Subject = message.Subject;

        var body = new BodyBuilder
        {
            TextBody = message.TextBody,
            HtmlBody = message.HtmlBody
        };

        email.Body = body.ToMessageBody();

        return email;
    }
}