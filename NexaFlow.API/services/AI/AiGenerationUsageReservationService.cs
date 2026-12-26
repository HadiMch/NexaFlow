using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.AI;

internal sealed class AiGenerationUsageReservationService(
    AppDbContext db,
    TimeProvider clock,
    IOptions<AiConversationOptions> options)
{
    internal async Task<bool> TryReserveAsync(
        AiConversationScope scope,
        Guid conversationId,
        Guid requestId,
        Guid leaseId,
        bool businessContextRequested,
        CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Usage reservation requires a transaction.");
        }

        var now = clock.GetUtcNow().UtcDateTime;

        var start = AiGenerationQuotaPolicy.GetDayStart(now);
        var end = start.AddDays(1);

        var daily = db.Set<AiGenerationUsage>()
            .AsNoTracking()
            .Where(item =>
                item.StartedAt >= start &&
                item.StartedAt < end);

        var accountUsage = await daily.CountAsync(
            item => item.UserId == scope.UserId, ct);

        var workspaceUsage = await daily.CountAsync(
            item => item.WorkspaceId == scope.WorkspaceId, ct);

        if (!AiGenerationQuotaPolicy.CanReserve(
                accountUsage,
                workspaceUsage,
                options.Value.MaximumDailyGenerationsPerAccount,
                options.Value.MaximumDailyGenerationsPerWorkspace))
        {
            return false;
        }

        db.Set<AiGenerationUsage>().Add(new AiGenerationUsage
        {
            UserId = scope.UserId,
            WorkspaceId = scope.WorkspaceId,
            ConversationId = conversationId,
            RequestId = requestId,
            LeaseId = leaseId,
            StartedAt = now,
            BusinessContextRequested = businessContextRequested
        });

        return true;
    }
}
