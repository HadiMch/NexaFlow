using Microsoft.Extensions.Options;
using NexaFlow.API.Options;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Services.Account;

public sealed class PasswordResetSubmissionService(
    PasswordResetRequestQueue queue,
    IOptions<AccountSecurityOptions> options,
    TimeProvider timeProvider)
{
    public bool TrySubmit(string? email)
    {
        if (!options.Value.PasswordResetEnabled)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(email) ||
            email.Length > 254 ||
            email.Any(char.IsControl))
        {
            return false;
        }

        var trimmedEmail = email.Trim();

        if (!EmailAddressValidator.IsValid(trimmedEmail))
        {
            return false;
        }

        return queue.TryEnqueue(
            new PasswordResetQueueItem(
                trimmedEmail,
                timeProvider.GetUtcNow()));
    }
}
