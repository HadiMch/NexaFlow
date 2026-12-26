using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.DTOs.AI;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Controllers;

public sealed partial class AiConversationsController
{
    [HttpGet]
    public async Task<ActionResult<AiConversationPageDto>> List(
        [FromQuery] AiConversationListRequestDto request,
        CancellationToken ct)
    {
        if (!IsEnabled)
        {
            return FeatureUnavailable();
        }

        var scope = await Resolve<AiConversationScopeResolver>()
            .ResolveAsync(ct);

        if (request.BeforeUpdatedAt.HasValue !=
                request.BeforeId.HasValue ||
            request.BeforeUpdatedAt is { Kind: not DateTimeKind.Utc } ||
            request.BeforeId == Guid.Empty)
        {
            return BadRequest(new
            {
                message = "Invalid conversation cursor."
            });
        }

        var result = await Resolve<AiConversationReadService>()
            .ListAsync(scope, request, ct);

        return Ok(result);
    }

    [HttpGet("{conversationId:guid}")]
    public async Task<ActionResult<AiConversationDetailDto>> Get(
        Guid conversationId,
        CancellationToken ct)
    {
        if (!IsEnabled)
        {
            return FeatureUnavailable();
        }

        var scope = await Resolve<AiConversationScopeResolver>()
            .ResolveAsync(ct);

        var result = await Resolve<AiConversationReadService>()
            .GetAsync(scope, conversationId, ct);

        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }
}
