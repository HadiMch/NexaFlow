namespace NexaFlow.API.Services.Account;

public interface IPasswordResetRequestProcessor
{
    Task<PasswordResetProcessingResult> ProcessAsync(
        PasswordResetQueueItem item,
        CancellationToken cancellationToken = default);
}
