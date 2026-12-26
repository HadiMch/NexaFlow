using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.AI;

namespace NexaFlow.API.Services.AI;

public sealed class AiConversationReadService(
    AppDbContext db,
    AiConversationMessageMapper mapper,
    AiConversationTitleProtector titleProtector)
{
    public async Task<AiConversationPageDto> ListAsync(
        AiConversationScope scope,
        AiConversationListRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request.BeforeUpdatedAt.HasValue !=
            request.BeforeId.HasValue ||
            request.BeforeUpdatedAt is { Kind: not DateTimeKind.Utc } ||
            request.BeforeId == Guid.Empty)
        {
            throw new ArgumentException("Invalid conversation cursor.");
        }

        var limit = Math.Clamp(request.Limit, 1, 100);
        var search = request.Search?.Trim();

        if (search?.Length > 160)
        {
            throw new ArgumentException("Invalid search query.");
        }

        var query = AiConversationQueries.ReadOnly(db, scope);

        var cursorTime = request.BeforeUpdatedAt;
        var cursorId = request.BeforeId;

        var items = new List<AiConversationSummaryDto>();

        const int batchSize = 100;

        while (items.Count <= limit)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var batchQuery = query;

            if (cursorTime is DateTime before &&
                cursorId is Guid beforeId)
            {
                batchQuery = batchQuery.Where(conversation =>
                    conversation.UpdatedAt < before ||
                    (conversation.UpdatedAt == before &&
                     conversation.Id.CompareTo(beforeId) < 0));
            }

            var batch = await batchQuery
                .OrderByDescending(item => item.UpdatedAt)
                .ThenByDescending(item => item.Id)
                .Select(item => new
                {
                    item.Id,
                    item.Title,
                    item.CreatedAt,
                    item.UpdatedAt,
                    MessageCount = item.Messages.Count
                })
                .Take(batchSize)
                .ToListAsync(cancellationToken);

            if (batch.Count == 0)
            {
                break;
            }

            foreach (var item in batch)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var title = titleProtector.Unprotect(
                    scope, item.Id, item.Title);

                if (!string.IsNullOrWhiteSpace(search) &&
                    !title.Contains(
                        search,
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                items.Add(new AiConversationSummaryDto(
                    item.Id,
                    title,
                    item.CreatedAt,
                    item.UpdatedAt,
                    item.MessageCount));

                if (items.Count > limit)
                {
                    break;
                }
            }

            if (items.Count > limit || batch.Count < batchSize)
            {
                break;
            }

            cursorTime = batch[^1].UpdatedAt;
            cursorId = batch[^1].Id;
        }

        var hasMore = items.Count > limit;

        if (hasMore)
        {
            items.RemoveAt(items.Count - 1);
        }

        var last = hasMore ? items.LastOrDefault() : null;

        return new AiConversationPageDto(
            items,
            hasMore,
            last?.UpdatedAt,
            last?.Id);
    }

    public async Task<AiConversationDetailDto?> GetAsync(
        AiConversationScope scope,
        Guid conversationId,
        CancellationToken cancellationToken = default)
    {
        var result = await AiConversationQueries
            .ReadOnly(db, scope)
            .Where(conversation =>
                conversation.Id == conversationId)
            .Select(conversation => new
            {
                conversation.Id,
                conversation.Title,
                conversation.CreatedAt,
                conversation.UpdatedAt,
                Messages = conversation.Messages
                    .OrderByDescending(message => message.Sequence)
                    .Take(50)
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (result is null)
        {
            return null;
        }

        return new AiConversationDetailDto(
            result.Id,
            titleProtector.Unprotect(scope, result.Id, result.Title),
            result.CreatedAt,
            result.UpdatedAt,
            result.Messages
                .OrderBy(message => message.Sequence)
                .Select(message => mapper.Map(scope, message))
                .ToList());
    }
}