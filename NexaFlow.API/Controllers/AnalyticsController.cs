
using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.DTOs.Analytics;
using NexaFlow.API.Services;
using NexaFlow.API.Services.Security;

namespace NexaFlow.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AnalyticsController(
    AnalyticsService analytics,
    TaskTrendService trends,
    WorkspaceRequestContext workspace) : ControllerBase
{
    [HttpGet("overview")]
    [ProducesResponseType(
        typeof(AnalyticsOverviewDto),
        StatusCodes.Status200OK)]
    public async Task<ActionResult<AnalyticsOverviewDto>> GetOverview(
        CancellationToken ct)
    {
        await workspace.GetRequiredWorkspaceIdAsync(ct);

        var overview = await analytics.GetOverviewAsync(ct);

        return Ok(overview);
    }

    [HttpGet("task-trends")]
    [ProducesResponseType(
        typeof(List<TaskTrendDto>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<TaskTrendDto>>> GetTaskTrends(
        [FromQuery] int days = 7,
        CancellationToken ct = default)
    {
        await workspace.GetRequiredWorkspaceIdAsync(ct);

        if (days is not (7 or 14 or 30))
        {
            return BadRequest(
                "The days parameter must be 7, 14, or 30.");
        }

        var result = await trends.GetTrendsAsync(days, ct);

        return Ok(result);
    }
}
