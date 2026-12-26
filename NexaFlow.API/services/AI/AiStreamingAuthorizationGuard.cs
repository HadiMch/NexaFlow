namespace NexaFlow.API.Services.AI;

internal sealed class AiStreamingAuthorizationGuard(
    AiConversationStreamingAuthorizationService authorization,
    AiConversationScope scope,
    Guid conversationId,
    TimeProvider clock,
    AiStreamingSessionAuthorizationService sessionAuthorization,
    Guid sessionId)
{
    private static readonly TimeSpan RevalidationInterval =
        TimeSpan.FromSeconds(2);

    private long? lastValidatedAt;

    internal async Task ValidateAsync(
        CancellationToken ct,
        bool force = false)
    {
        ct.ThrowIfCancellationRequested();

        if (!force &&
            lastValidatedAt is long previous &&
            clock.GetElapsedTime(previous) <
                RevalidationInterval)
        {
            return;
        }

        if (!await sessionAuthorization.IsAuthorizedAsync(
                sessionId, scope.UserId, ct))
        {
            throw new AiStreamingAuthorizationException();
        }

        if (!await authorization.IsAuthorizedAsync(
                scope, conversationId, ct))
        {
            throw new AiStreamingAuthorizationException();
        }

        lastValidatedAt = clock.GetTimestamp();
    }
}

public sealed class AiStreamingAuthorizationException
    : Exception
{
    public AiStreamingAuthorizationException()
        : base("Conversation access is no longer available.")
    {
    }
}
