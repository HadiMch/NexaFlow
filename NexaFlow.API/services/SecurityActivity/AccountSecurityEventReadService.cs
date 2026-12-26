using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.SecurityActivity;

namespace NexaFlow.API.Services.SecurityActivity;

public sealed class AccountSecurityEventReadService(
    AppDbContext db)
{
    public const int DefaultPageSize = 20;
    public const int MaximumPageSize = 50;
    public const int MaximumPage = 100;

    public async Task<AccountSecurityEventPageDto> ListAsync(
        string userId,
        int page = 1,
        int pageSize = DefaultPageSize,
        CancellationToken ct = default,
        DateTimeOffset? fromUtc = null,
        DateTimeOffset? toUtc = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(userId);

        if (page < 1 || page > MaximumPage)
        {
            throw new ArgumentOutOfRangeException(nameof(page));
        }

        if (pageSize < 1 || pageSize > MaximumPageSize)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize));
        }

        if (fromUtc.HasValue != toUtc.HasValue ||
            (fromUtc.HasValue && toUtc.HasValue &&
             (toUtc.Value <= fromUtc.Value ||
              toUtc.Value - fromUtc.Value > TimeSpan.FromHours(26))))
        {
            throw new ArgumentException("Invalid security activity date range.");
        }

        var query = db.AccountSecurityEvents
            .AsNoTracking()
            .Where(item => item.UserId == userId);

        if (fromUtc.HasValue && toUtc.HasValue)
        {
            var start = fromUtc.Value.UtcDateTime;
            var end = toUtc.Value.UtcDateTime;

            query = query.Where(item =>
                item.OccurredAt >= start &&
                item.OccurredAt < end);
        }

        var records = await query
            .OrderByDescending(item => item.OccurredAt)
            .ThenByDescending(item => item.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize + 1)
            .Select(item => new
            {
                item.Id,
                item.Type,
                item.OccurredAt,
                item.UserAgent,
                item.AffectedSessionCount
            })
            .ToListAsync(ct);

        var items = records
            .Take(pageSize)
            .Select(item => new AccountSecurityEventResponseDto(
                item.Id,
                item.Type.ToString(),
                item.OccurredAt,
                item.UserAgent,
                item.AffectedSessionCount))
            .ToList();

        return new AccountSecurityEventPageDto(
            items,
            page,
            pageSize,
            page < MaximumPage && records.Count > pageSize);
    }
}
