using System.Collections.Concurrent;
using NexaFlow.API.Services.Email;

namespace NexaFlow.API.Tests.Helpers.Email;

public sealed class TestEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> messages =
        new();

    public bool FailDelivery { get; set; }

    public bool CancelDelivery { get; set; }

    public IReadOnlyList<EmailMessage> Messages =>
        messages.ToArray();

    public Task SendAsync(
        EmailMessage message,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (CancelDelivery)
        {
            throw new OperationCanceledException(
                "Simulated email delivery cancellation.");
        }

        if (FailDelivery)
        {
            throw new EmailDeliveryException();
        }

        messages.Enqueue(message);

        return Task.CompletedTask;
    }

    public void Clear()
    {
        messages.Clear();
    }
}