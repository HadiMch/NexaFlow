using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.AI;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.AI;

public sealed class AiConversationCreationService(
    AppDbContext db,
    TimeProvider timeProvider,
    IOptions<AiConversationOptions> options,
    AiConversationTitleProtector titleProtector)
{
    public Task<AiConversationSummaryDto?> CreateAsync(
        AiConversationScope scope,
        CancellationToken cancellationToken = default)
    {
        return new AiConversationMutationTransaction(db)
            .ExecuteAsync<AiConversationSummaryDto?>(
                scope,
                () => CreateCoreAsync(scope, cancellationToken),
                null,
                cancellationToken);
    }

    private async Task<AiConversationSummaryDto?> CreateCoreAsync(
        AiConversationScope scope,
        CancellationToken ct)
    {
        var count = await db.AiConversations
            .CountAsync(conversation =>
                conversation.UserId == scope.UserId &&
                conversation.WorkspaceId == scope.WorkspaceId,
                ct);

        if (count >= options.Value
                .MaximumConversationsPerWorkspaceAccount)
        {
            throw new AiConversationCapacityException(
                "Conversation limit reached. Delete an existing conversation before creating another.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var conversation = new AiConversation
        {
            UserId = scope.UserId,
            WorkspaceId = scope.WorkspaceId,
            HasCustomTitle = false,
            CreatedAt = now,
            UpdatedAt = now
        };

        conversation.Title = titleProtector.Protect(
            scope,
            conversation.Id,
            AiConversationTitles.DefaultTitle);

        db.AiConversations.Add(conversation);

        await db.SaveChangesAsync(ct);

        return new AiConversationSummaryDto(
            conversation.Id,
            AiConversationTitles.DefaultTitle,
            conversation.CreatedAt,
            conversation.UpdatedAt,
            0);
    }
}
