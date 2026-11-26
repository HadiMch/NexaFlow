namespace NexaFlow.API.Services.Account;

public sealed class PasswordResetQueueItem
{
    public PasswordResetQueueItem(
        string email,
        DateTimeOffset submittedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        if (email.Length > 254 ||
            email.Any(char.IsControl))
        {
            throw new ArgumentException(
                "Invalid recovery email address.",
                nameof(email));
        }

        Email = email.Trim();
        SubmittedAt = submittedAt;
    }

    public string Email { get; }

    public DateTimeOffset SubmittedAt { get; }

    public override string ToString() =>
        nameof(PasswordResetQueueItem);
}
