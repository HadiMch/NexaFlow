using NexaFlow.API.Services.AI;

using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NexaFlow.API.DTOs.AI;
using NexaFlow.API.Extensions;
using NexaFlow.API.Services;
using NexaFlow.API.Services.Security;

namespace NexaFlow.API.Controllers;

/// <summary>
/// Provides AI-powered business assistance.
/// </summary>


[ApiController]
[Route("api/ai-assistant")]
public class AiAssistantController : ControllerBase
{
    private readonly AiAssistantService _assistantService;
    private readonly ILogger<AiAssistantController> _logger;
    private readonly WorkspaceRequestContext _workspace;

    public AiAssistantController(AiAssistantService assistantService,
           ILogger<AiAssistantController> logger, WorkspaceRequestContext workspace)
    {
        _assistantService = assistantService;
        _logger = logger;
        _workspace = workspace;
    }

    /// <summary>
    /// Sends a message to the AI assistant.
    /// </summary>

    [HttpPost("chat")]
    [EnableRateLimiting(AiRateLimitingExtensions.PolicyName)]
    [ProducesResponseType(typeof(AiChatResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [ProducesResponseType(StatusCodes.Status504GatewayTimeout)]
    public async Task<ActionResult<AiChatResponseDto>> Chat([FromBody] AiChatRequestDto request)
    {
        await _workspace.GetRequiredWorkspaceIdAsync(HttpContext.RequestAborted);

        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return BadRequest(new
            {
                message = "Message cannot be empty."
            });
        }

        if (request.History == null || request.History.Count > 10)
        {
            return BadRequest(new
            {
                message = "History cannot exceed 10 messages."
            });
        }

        foreach (var entry in request.History)
        {
            if (entry == null || (entry.Role != "user" && entry.Role != "assistant") ||
                string.IsNullOrWhiteSpace(entry.Content) ||
                entry.Content.Length > 2000)
            {
                return BadRequest(new
                {
                    message = "Invalid conversation history."
                });
            }
        }

        try
        {
            var scope = await HttpContext.RequestServices
                .GetRequiredService<AiConversationScopeResolver>()
                .ResolveAsync(HttpContext.RequestAborted);

            var result = await HttpContext.RequestServices
                .GetRequiredService<AiLegacyGenerationUsageService>()
                .GenerateAsync(
                    scope,
                    token => _assistantService.AskAsync(
                        request.Message, request.History, token),
                    HttpContext.RequestAborted);

            if (result is null)
            {
                return Forbid();
            }
            return Ok(result);
        }
        catch (AiGenerationQuotaExceededException)
        {
            return StatusCode(429, new
            {
                code = "daily_quota_exceeded",
                message = "The daily AI generation limit has been reached. Try again after midnight UTC."
            });
        }

        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.TooManyRequests)
        {
            _logger.LogWarning("Groq rate limit reached.");

            return StatusCode(429, new
            {
                message = "AI rate limit reached. Try again later."
            });
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, " Groq request failed.");

            return StatusCode(502, new
            {
                message = "The AI provider could not complete the request."
            });
        }
        catch (OperationCanceledException)
            when (HttpContext.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Groq request timed out.");

            return StatusCode(504, new
            {
                message = "AI request timed out."
            });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, " AI configuration or response error.");

            return StatusCode(503, new
            {
                message = "The AI assistant is temporarily unavailable."
            });
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Invalid Groq response.");

            return StatusCode(502, new
            {
                message = "Invalid response from the AI provider."
            });
        }
    }
}
