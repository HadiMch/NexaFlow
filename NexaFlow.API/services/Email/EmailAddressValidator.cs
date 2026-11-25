using MimeKit;

namespace NexaFlow.API.Services.Email;

public static class EmailAddressValidator
{
    public static bool IsValid(string? address)
    {
        if (string.IsNullOrWhiteSpace(address) ||
            address.Length > 254 ||
            address.Any(char.IsControl))
        {
            return false;
        }

        if (!MailboxAddress.TryParse(address, out var mailbox))
        {
            return false;
        }

        return string.IsNullOrEmpty(mailbox.Name) &&
            string.Equals(
                mailbox.Address,
                address,
                StringComparison.Ordinal) &&
            mailbox.Address.Contains('@');
    }
}