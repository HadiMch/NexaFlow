using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.Search;

namespace NexaFlow.API.Services.Search;

public sealed class GlobalSearchService(AppDbContext db)
{
    public const int MaximumQueryLength = 100;
    public const int MaximumResults = 30;

    public static string EscapePattern(string value)
    {
        return value
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");
    }

    public async Task<IReadOnlyList<GlobalSearchResultDto>> SearchAsync(
        Guid workspaceId,
        string query,
        CancellationToken ct)
    {
        var term = query.Trim();

        if (term.Length is < 1 or > MaximumQueryLength)
            throw new ArgumentException(
                "Invalid search query.", nameof(query));

        var escaped = EscapePattern(term);
        var prefix = $"{escaped}%";
        var contains = $"%{escaped}%";

        var customers = await db.Customers
            .AsNoTracking()
            .Where(x => x.WorkspaceId == workspaceId)
            .Where(x =>
                EF.Functions.ILike(x.Name, contains, "\\") ||
                EF.Functions.ILike(x.Email, contains, "\\") ||
                EF.Functions.ILike(x.Phone, contains, "\\") ||
                x.Activities.Any(activity =>
                    EF.Functions.ILike(activity.Type, contains, "\\") ||
                    EF.Functions.ILike(activity.Description, contains, "\\")))
            .Select(x => new
            {
                x.Id,
                Title = x.Name,
                Description = x.Email,
                Score =
                    EF.Functions.ILike(x.Name, escaped, "\\") ? 100 :
                    EF.Functions.ILike(x.Name, prefix, "\\") ? 90 :
                    EF.Functions.ILike(x.Name, contains, "\\") ? 80 :
                    60
            })
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Title)
            .ThenBy(x => x.Id)
            .Take(MaximumResults)
            .Select(x => new GlobalSearchResultDto(
                "Customers",
                x.Id,
                x.Title,
                x.Description,
                x.Score))
            .ToListAsync(ct);

        var products = await db.Products
            .AsNoTracking()
            .Where(x => x.WorkspaceId == workspaceId)
            .Where(x =>
                EF.Functions.ILike(x.Name, contains, "\\") ||
                EF.Functions.ILike(x.SKU, contains, "\\"))
            .Select(x => new
            {
                x.Id,
                Title = x.Name,
                Description = x.SKU,
                Score =
                    EF.Functions.ILike(x.Name, escaped, "\\") ? 100 :
                    EF.Functions.ILike(x.Name, prefix, "\\") ? 90 :
                    EF.Functions.ILike(x.Name, contains, "\\") ? 80 :
                    60
            })
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Title)
            .ThenBy(x => x.Id)
            .Take(MaximumResults)
            .Select(x => new GlobalSearchResultDto(
                "Inventory",
                x.Id,
                x.Title,
                x.Description,
                x.Score))
            .ToListAsync(ct);

        var tasks = await db.BusinessTasks
            .AsNoTracking()
            .Where(x => x.WorkspaceId == workspaceId)
            .Where(x =>
                EF.Functions.ILike(x.Title, contains, "\\") ||
                (x.Description != null &&
                    EF.Functions.ILike(x.Description, contains, "\\")) ||
                EF.Functions.ILike(x.Priority, contains, "\\") ||
                EF.Functions.ILike(x.Status, contains, "\\"))
            .Select(x => new
            {
                x.Id,
                x.Title,
                Description = x.Status,
                Score =
                    EF.Functions.ILike(x.Title, escaped, "\\") ? 100 :
                    EF.Functions.ILike(x.Title, prefix, "\\") ? 90 :
                    EF.Functions.ILike(x.Title, contains, "\\") ? 80 :
                    60
            })
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Title)
            .ThenBy(x => x.Id)
            .Take(MaximumResults)
            .Select(x => new GlobalSearchResultDto(
                "Tasks",
                x.Id,
                x.Title,
                x.Description,
                x.Score))
            .ToListAsync(ct);

        return customers
            .Concat(products)
            .Concat(tasks)
            .DistinctBy(x => (x.Category, x.Id))
            .OrderByDescending(x => x.Score)
            .ThenBy(x => x.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.Category)
            .ThenBy(x => x.Id)
            .Take(MaximumResults)
            .ToArray();
    }
}
