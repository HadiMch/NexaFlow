using Microsoft.AspNetCore.Mvc;
using NexaFlow.API.DTOs.AI;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Controllers;

public sealed partial class AiConversationsController
{
    [HttpPost]
    public async Task<ActionResult<AiConversationSummaryDto>> Create(
        CancellationToken ct)
    {
        if (!IsEnabled)
        {
            return FeatureUnavailable();
        }

        var scope = await Resolve<AiConversationScopeResolver>()
            .ResolveAsync(ct);

        try
        {
            var result =
                await Resolve<AiConversationCreationService>()
                    .CreateAsync(scope, ct);

            if (result is null)
            {
                return Forbid();
            }

            return CreatedAtAction(
                nameof(Get),
                new { conversationId = result.Id },
                result);
        }
        catch (AiConversationCapacityException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPut("{conversationId:guid}/title")]
    public async Task<IActionResult> Rename(
        Guid conversationId,
        [FromBody] RenameAiConversationRequestDto request,
        CancellationToken ct)
    {
        if (!IsEnabled)
        {
            return FeatureUnavailable();
        }

        var scope = await Resolve<AiConversationScopeResolver>()
            .ResolveAsync(ct);

        var title = AiConversationTitles.Normalize(request.Title);

        if (title is null)
        {
            return BadRequest(new
            {
                message = "Enter a valid conversation title."
            });
        }

        var renamed =
            await Resolve<AiConversationManagementService>()
                .RenameAsync(scope, conversationId, title, ct);

        return renamed ? NoContent() : NotFound();
    }

    [HttpDelete("{conversationId:guid}")]
    public async Task<IActionResult> Delete(
        Guid conversationId,
        CancellationToken ct)
    {
        if (!IsEnabled)
        {
            return FeatureUnavailable();
        }

        var scope = await Resolve<AiConversationScopeResolver>()
            .ResolveAsync(ct);

        var deleted =
            await Resolve<AiConversationManagementService>()
                .DeleteAsync(scope, conversationId, ct);

        return deleted ? NoContent() : NotFound();
    }
}
