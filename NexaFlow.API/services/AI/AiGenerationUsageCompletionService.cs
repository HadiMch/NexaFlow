using NexaFlow.API.Models;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;

namespace NexaFlow.API.Services.AI;

public sealed class AiGenerationUsageCompletionService(
    AppDbContext db,
    TimeProvider clock)
{
    public async Task<bool> CompleteAsync(
        AiConversationScope scope,
        Guid leaseId,
        string status,
        string? model,
        int? promptTokens,
        int? completionTokens,
        CancellationToken ct = default)
    {
        if (status is not ("Completed" or "Failed" or "Cancelled"))
        {
            throw new ArgumentException(
                "Invalid generation outcome.", nameof(status));
        }

        if (promptTokens is < 0 ||
            completionTokens is < 0 ||
            model?.Length > 160)
        {
            throw new ArgumentException(
                "Invalid provider usage metadata.");
        }

        var now = clock.GetUtcNow().UtcDateTime;

        var affected = await db.Set<AiGenerationUsage>()
            .Where(item =>
                item.LeaseId == leaseId &&
                item.UserId == scope.UserId &&
                item.WorkspaceId == scope.WorkspaceId &&
                item.Status == "Reserved")
            .ExecuteUpdateAsync(update => update
                .SetProperty(item => item.Status, status)
                .SetProperty(
                    item => item.CompletedAt,
                    item => item.StartedAt > now
                        ? item.StartedAt : now)
                .SetProperty(item => item.Model, model)
                .SetProperty(item => item.PromptTokens, promptTokens)
                .SetProperty(item => item.CompletionTokens,
                    completionTokens),
                ct);

        return affected == 1;
    }
}
