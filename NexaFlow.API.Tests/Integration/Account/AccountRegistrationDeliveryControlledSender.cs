using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Tests.Integration.Account;

internal sealed class AccountRegistrationDeliveryControlledSender(
    Func<EmailMessage, CancellationToken, Task> send)
    : IEmailSender
{
    private int attempts;

    public int Attempts => Volatile.Read(ref attempts);

    public Task SendAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref attempts);

        return send(message, cancellationToken);
    }
}
