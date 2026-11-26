using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Unit.Account;

internal sealed class PasswordResetWorkerTestProcessor(
    Func<PasswordResetQueueItem,
        CancellationToken,
        Task<PasswordResetProcessingResult>> handler)
    : IPasswordResetRequestProcessor
{
    public Task<PasswordResetProcessingResult> ProcessAsync(
        PasswordResetQueueItem item,
        CancellationToken cancellationToken = default)
    {
        return handler(item, cancellationToken);
    }
}
