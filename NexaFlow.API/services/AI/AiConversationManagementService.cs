using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.AI;

public sealed class AiConversationManagementService(
    AppDbContext db,
    TimeProvider timeProvider,
    AiConversationTitleProtector titleProtector)
{
    public Task<bool> RenameAsync(
        AiConversationScope scope,
        Guid conversationId,
        string title,
        CancellationToken cancellationToken = default)
    {
        var normalized = AiConversationTitles.Normalize(title);

        if (normalized is null)
        {
            throw new ArgumentException(
                "Invalid conversation title.",
                nameof(title));
        }

        return new AiConversationMutationTransaction(db)
            .ExecuteAsync(
                scope,
                () => RenameCoreAsync(
                    scope,
                    conversationId,
                    normalized,
                    cancellationToken),
                false,
                cancellationToken);
    }

    private async Task<bool> RenameCoreAsync(
        AiConversationScope scope,
        Guid conversationId,
        string title,
        CancellationToken ct)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var stamp = Guid.NewGuid();
        var encryptedTitle = titleProtector.Protect(scope, conversationId, title);

        var affected = await AiConversationQueries
            .Authorized(db, scope)
            .Where(conversation =>
                conversation.Id == conversationId)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        conversation => conversation.Title,
                        encryptedTitle)
                    .SetProperty(
                        conversation => conversation.HasCustomTitle,
                        true)
                    .SetProperty(
                        conversation => conversation.UpdatedAt,
                        conversation =>
                            conversation.UpdatedAt > now
                                ? conversation.UpdatedAt
                                : now)
                    .SetProperty(
                        conversation => conversation.ConcurrencyStamp,
                        stamp),
                ct);

        return affected == 1;
    }

    public Task<bool> DeleteAsync(
        AiConversationScope scope,
        Guid conversationId,
        CancellationToken cancellationToken = default)
    {
        return new AiConversationMutationTransaction(db)
            .ExecuteAsync(
                scope,
                async () =>
                {
                    var affected = await AiConversationQueries
                        .Authorized(db, scope)
                        .Where(conversation =>
                            conversation.Id == conversationId)
                        .ExecuteDeleteAsync(cancellationToken);

                    return affected == 1;
                },
                false,
                cancellationToken);
    }
}
