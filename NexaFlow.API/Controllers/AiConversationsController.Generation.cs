using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NexaFlow.API.DTOs.AI;
using NexaFlow.API.Extensions;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Controllers;

public sealed partial class AiConversationsController
{
    [HttpPost("{conversationId:guid}/messages")]
    [EnableRateLimiting(AiRateLimitingExtensions.PolicyName)]
    public async Task<ActionResult<AiConversationTurnDto>> Send(
        Guid conversationId,
        [FromBody] AiConversationSendRequestDto request,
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
                await Resolve<AiConversationGenerationService>()
                    .GenerateAsync(
                        scope, conversationId, request, ct);

            switch (result.Status)
            {
                case AiConversationGenerationStatus.Completed
                    when result.Turn is not null:
                    return Ok(result.Turn);

                case AiConversationGenerationStatus.NotFound:
                    return NotFound();

                case AiConversationGenerationStatus.InvalidRequest:
                    return BadRequest(new
                    {
                        message = "Enter a valid message."
                    });

                case AiConversationGenerationStatus.Busy:
                    return Conflict(new
                    {
                        message = "A response is already being generated.",
                        code = "generation_busy"
                    });

                case AiConversationGenerationStatus.CapacityReached:
                    return Conflict(new
                    {
                        message = "This conversation has reached its message limit.",
                        code = "conversation_capacity"
                    });

                case AiConversationGenerationStatus.Conflict:
                    return Conflict(new
                    {
                        message = "The conversation has changed. Refresh it before retrying.",
                        code = "conversation_conflict"
                    });

                case AiConversationGenerationStatus.Disabled:
                    return FeatureUnavailable();

                default:
                    return FeatureUnavailable();
            }
        }
        catch (AiGenerationQuotaExceededException)
        {
            return StatusCode(429, new
            {
                code = "daily_quota_exceeded",
                message = "The daily AI generation limit has been reached. Try again after midnight UTC."
            });
        }

        catch (OperationCanceledException)
            when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            return StatusCode(504, new
            {
                message = "The AI response timed out. Please try again."
            });
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.TooManyRequests)
        {
            return StatusCode(429, new
            {
                message = "The AI service is busy. Please try again later."
            });
        }
        catch (HttpRequestException)
        {
            return StatusCode(502, new
            {
                message = "The AI provider could not complete the request."
            });
        }
        catch (JsonException)
        {
            return StatusCode(502, new
            {
                message = "The AI provider returned an invalid response."
            });
        }
        catch (AiConversationCapacityException ex)
        {
            return Conflict(new
            {
                message = ex.Message,
                code = "conversation_capacity"
            });
        }
    }
}
