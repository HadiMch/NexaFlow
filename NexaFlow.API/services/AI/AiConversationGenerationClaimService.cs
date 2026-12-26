using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.AI;

public sealed class AiConversationGenerationClaimService(
    AppDbContext db,
    TimeProvider timeProvider,
    IOptions<AiConversationOptions> options)
{
    public Task<AiConversationGenerationClaimResult> AcquireAsync(
        AiConversationScope scope,
        Guid conversationId,
        Guid requestId,
        CancellationToken ct = default,
        bool businessContextRequested = false)
    {
        if (conversationId == Guid.Empty ||
            requestId == Guid.Empty)
        {
            throw new ArgumentException(
                "Invalid generation request identifiers.");
        }

        return new AiConversationMutationTransaction(db)
            .ExecuteAsync(
                scope,
                () => AcquireCoreAsync(
                    scope, conversationId, requestId, ct, businessContextRequested),
                new AiConversationGenerationClaimResult(
                    AiConversationGenerationClaimStatus.NotFound),
                ct);
    }

    private async Task<AiConversationGenerationClaimResult>
        AcquireCoreAsync(
            AiConversationScope scope,
            Guid conversationId,
            Guid requestId,
            CancellationToken ct, bool businessContextRequested)
    {
        var conversation = await AiConversationQueries
            .ReadOnly(db, scope)
            .Where(item => item.Id == conversationId)
            .Select(item => new
            {
                item.Id,
                MessageCount = item.Messages.Count,
                Completed = item.Messages.Any(message =>
                    message.RequestId == requestId &&
                    message.Role == "assistant")
            })
            .SingleOrDefaultAsync(ct);

        if (conversation is null)
        {
            return new(
                AiConversationGenerationClaimStatus.NotFound);
        }

        if (conversation.Completed)
        {
            return new(
                AiConversationGenerationClaimStatus.AlreadyCompleted);
        }

        if (conversation.MessageCount >
            options.Value.MaximumMessagesPerConversation - 2)
        {
            return new(
                AiConversationGenerationClaimStatus.CapacityReached);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var existing = await db.AiConversationGenerationClaims
            .SingleOrDefaultAsync(item =>
                item.ConversationId == conversationId,
                ct);

        if (existing is not null && existing.ExpiresAt > now)
        {
            return new(
                AiConversationGenerationClaimStatus.Busy);
        }

        var leaseId = Guid.NewGuid();

        var usage = new AiGenerationUsageReservationService(
            db, timeProvider, options);

        if (!await usage.TryReserveAsync(
                scope,
                conversationId,
                requestId,
                leaseId,
                businessContextRequested,
                ct))
        {
            throw new AiGenerationQuotaExceededException();
        }

        var expiresAt = now.AddSeconds(
            options.Value.GenerationTimeoutSeconds + 60);

        if (existing is null)
        {
            db.AiConversationGenerationClaims.Add(
                new AiConversationGenerationClaim
                {
                    ConversationId = conversationId,
                    RequestId = requestId,
                    LeaseId = leaseId,
                    CreatedAt = now,
                    ExpiresAt = expiresAt
                });
        }
        else
        {
            existing.RequestId = requestId;
            existing.LeaseId = leaseId;
            existing.CreatedAt = now;
            existing.ExpiresAt = expiresAt;
        }

        await db.SaveChangesAsync(ct);

        return new(
            AiConversationGenerationClaimStatus.Acquired,
            leaseId,
            expiresAt);
    }
}
