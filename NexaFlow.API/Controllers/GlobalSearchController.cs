using Microsoft.AspNetCore.RateLimiting;
using NexaFlow.API.Extensions;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.DTOs.Search;
using NexaFlow.API.Services.Search;
using NexaFlow.API.Services.Security;

namespace NexaFlow.API.Controllers;

[ApiController]
[Authorize]
[Route("api/search")]
[EnableRateLimiting(GlobalSearchRateLimitingExtensions.PolicyName)]
[ResponseCache(
    NoStore = true,
    Location = ResponseCacheLocation.None)]
public sealed class GlobalSearchController(
    GlobalSearchService search,
    WorkspaceRequestContext workspace) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<GlobalSearchResultDto>>> Get(
        [FromQuery] string? q,
        CancellationToken ct)
    {
        var workspaceId =
            await workspace.GetRequiredWorkspaceIdAsync(ct);

        var query = q?.Trim() ?? string.Empty;

        if (query.Length == 0)
            return Ok(Array.Empty<GlobalSearchResultDto>());

        if (query.Length > GlobalSearchService.MaximumQueryLength ||
            query.Any(char.IsControl))
        {
            return BadRequest("Invalid search query.");
        }

        return Ok(await search.SearchAsync(
            workspaceId,
            query,
            ct));
    }
}
