using System.Data;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.AI;
using NexaFlow.API.Models;

namespace NexaFlow.API.Services.AI;

public sealed class AiConversationTurnWriter(
    AppDbContext db,
    TimeProvider timeProvider,
    AiConversationContentProtector protector,
    AiConversationMessageMapper mapper,
    AiConversationTitleProtector titleProtector,
    Microsoft.Extensions.Options.IOptions<NexaFlow.API.Options.AiConversationOptions> options)
{
    public async Task<AiConversationTurnDto?> AppendAsync(
        AiConversationScope scope,
        AiConversationGenerationSnapshot snapshot,
        string question,
        string reply,
        string? model,
        Guid requestId,
        Guid leaseId,
        CancellationToken cancellationToken = default,
        bool? businessContextRequested = null)
    {
        var userContent =
            AiConversationMessageValidator.NormalizeUserMessage(
                question);

        var assistantContent =
            AiConversationMessageValidator.NormalizeAssistantMessage(
                reply);

        if (requestId == Guid.Empty ||
            userContent is null ||
            assistantContent is null ||
            model?.Length > 160 ||
            snapshot.LastSequence < 0 ||
            snapshot.LastSequence > int.MaxValue - 2)
        {
            throw new ArgumentException(
                "Invalid conversation turn.");
        }

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var committed = false;

        try
        {
            var authorization =
                new AiConversationAuthorizationLockService(db);

            if (!await authorization.AcquireAsync(
                    scope,
                    cancellationToken))
            {
                return null;
            }

            var leaseValidator =
                new AiConversationGenerationLeaseValidator(
                    db, timeProvider);

            if (!await leaseValidator.IsCurrentAsync(
                    scope,
                    snapshot.ConversationId,
                    requestId,
                    leaseId,
                    cancellationToken))
            {
                return null;
            }

            var messageCount = await AiConversationQueries
                .Authorized(db, scope)
                .Where(conversation =>
                    conversation.Id == snapshot.ConversationId &&
                    conversation.ConcurrencyStamp ==
                        snapshot.ConcurrencyStamp)
                .Select(conversation =>
                    (int?)conversation.Messages.Count)
                .SingleOrDefaultAsync(cancellationToken);

            if (messageCount is null)
            {
                return null;
            }

            if (messageCount.Value >
                options.Value.MaximumMessagesPerConversation - 2)
            {
                throw new AiConversationCapacityException(
                    "This conversation has reached its message limit. Start a new conversation to continue.");
            }

            var now = timeProvider.GetUtcNow().UtcDateTime;
            var stamp = Guid.NewGuid();

            var generatedTitle = titleProtector.Protect(
                scope,
                snapshot.ConversationId,
                AiConversationTitles.FromPrompt(userContent));

            var affected = await AiConversationQueries
                .Authorized(db, scope)
                .Where(conversation =>
                    conversation.Id == snapshot.ConversationId &&
                    conversation.ConcurrencyStamp ==
                        snapshot.ConcurrencyStamp)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            conversation => conversation.Title,
                            conversation =>
                                snapshot.LastSequence == 0 &&
                                !conversation.HasCustomTitle
                                    ? generatedTitle
                                    : conversation.Title)
                        .SetProperty(
                            conversation => conversation.UpdatedAt,
                            conversation =>
                                conversation.UpdatedAt > now
                                    ? conversation.UpdatedAt
                                    : now)
                        .SetProperty(
                            conversation => conversation.ConcurrencyStamp,
                            stamp),
                    cancellationToken);

            if (affected != 1)
            {
                return null;
            }

            var conversation = await AiConversationQueries
                .ReadOnly(db, scope)
                .SingleOrDefaultAsync(item =>
                    item.Id == snapshot.ConversationId &&
                    item.ConcurrencyStamp == stamp,
                    cancellationToken);

            if (conversation is null)
            {
                return null;
            }

            var userMessage = new AiConversationMessage
            {
                ConversationId = conversation.Id,
                RequestId = requestId,
                BusinessContextRequested = businessContextRequested,
                Sequence = snapshot.LastSequence + 1,
                Role = "user",
                Content = userContent,
                CreatedAt = now
            };

            var assistantMessage = new AiConversationMessage
            {
                ConversationId = conversation.Id,
                RequestId = requestId,
                BusinessContextRequested = businessContextRequested,
                Sequence = snapshot.LastSequence + 2,
                Role = "assistant",
                Content = assistantContent,
                Model = model,
                CreatedAt = now
            };

            userMessage.Content = protector.Protect(
                scope,
                conversation.Id,
                userMessage.Id,
                userContent);

            assistantMessage.Content = protector.Protect(
                scope,
                conversation.Id,
                assistantMessage.Id,
                assistantContent);

            db.AiConversationMessages.AddRange(
                userMessage,
                assistantMessage);

            await db.SaveChangesAsync(cancellationToken);

            var authorized = await AiConversationQueries
                .ReadOnly(db, scope)
                .AnyAsync(item =>
                    item.Id == conversation.Id &&
                    item.ConcurrencyStamp == stamp,
                    cancellationToken);

            if (!authorized)
            {
                return null;
            }

            var completionTime = timeProvider.GetUtcNow().UtcDateTime;
            var released = await db.AiConversationGenerationClaims
                .Where(claim =>
                    claim.ConversationId == conversation.Id &&
                    claim.RequestId == requestId &&
                    claim.LeaseId == leaseId &&
                    claim.ExpiresAt > completionTime)
                .ExecuteDeleteAsync(cancellationToken);

            if (released != 1)
            {
                return null;
            }

            cancellationToken.ThrowIfCancellationRequested();

            await transaction.CommitAsync(CancellationToken.None);

            committed = true;

            return new AiConversationTurnDto(
                conversation.Id,
                mapper.Map(scope, userMessage),
                mapper.Map(scope, assistantMessage),
                titleProtector.Unprotect(scope, conversation.Id, conversation.Title),
                conversation.UpdatedAt);
        }
        finally
        {
            if (!committed)
            {
                try
                {
                    await transaction.RollbackAsync(
                        CancellationToken.None);
                }
                finally
                {
                    db.ChangeTracker.Clear();
                }
            }
        }
    }

}
