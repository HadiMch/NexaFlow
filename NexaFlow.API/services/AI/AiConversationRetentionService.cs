using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.AI;

public sealed class AiConversationRetentionService(
    AppDbContext db,
    TimeProvider timeProvider,
    IOptions<AiConversationOptions> options)
{
    public async Task<int> DeleteExpiredBatchAsync(
        CancellationToken ct = default)
    {
        if (!options.Value.Enabled)
        {
            return 0;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;

        var cutoff = now.AddDays(
            -options.Value.RetentionDays);

        var eligible = db.AiConversations
            .Where(conversation =>
                conversation.UpdatedAt < cutoff &&
                !db.AiConversationGenerationClaims.Any(claim =>
                    claim.ConversationId == conversation.Id &&
                    claim.ExpiresAt > now));

        var ids = await eligible
            .OrderBy(conversation => conversation.UpdatedAt)
            .ThenBy(conversation => conversation.Id)
            .Select(conversation => conversation.Id)
            .Take(100)
            .ToListAsync(ct);

        if (ids.Count == 0)
        {
            return 0;
        }

        return await eligible
            .Where(conversation =>
                ids.Contains(conversation.Id))
            .ExecuteDeleteAsync(ct);
    }
}
