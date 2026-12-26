using System.Data;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NexaFlow.API.Extensions;
using NexaFlow.API.Services;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Controllers;

public sealed partial class AiConversationsController
{
    [HttpGet("business-insights")]
    [EnableRateLimiting(AiRateLimitingExtensions.PolicyName)]
    public async Task<IActionResult> GetBusinessInsights(
        CancellationToken ct)
    {
        if (!IsEnabled)
        {
            return FeatureUnavailable();
        }

        var db = Resolve<AppDbContext>();

        await using var transaction =
            await db.Database.BeginTransactionAsync(
                IsolationLevel.RepeatableRead, ct);

        await Resolve<AiConversationScopeResolver>()
            .ResolveAsync(ct);

        var overview = await Resolve<AnalyticsService>()
            .GetOverviewAsync(ct);

        var result = AiBusinessInsightsBuilder.Build(
            overview,
            Resolve<TimeProvider>().GetUtcNow().UtcDateTime);

        await transaction.CommitAsync(ct);

        return Ok(result);
    }
}
