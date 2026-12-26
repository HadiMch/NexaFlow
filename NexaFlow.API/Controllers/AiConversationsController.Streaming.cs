using NexaFlow.API.Services.Sessions;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using NexaFlow.API.DTOs.AI;
using NexaFlow.API.Extensions;
using NexaFlow.API.Options;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Controllers;

public sealed partial class AiConversationsController
{
    private static readonly JsonSerializerOptions StreamJsonOptions =
        new(JsonSerializerDefaults.Web);

    [HttpPost("{conversationId:guid}/messages/stream")]
    [EnableRateLimiting(AiRateLimitingExtensions.PolicyName)]
    public async Task<IActionResult> StreamMessage(
        Guid conversationId,
        [FromBody] AiConversationSendRequestDto request,
        CancellationToken ct)
    {
        var settings =
            Resolve<IOptions<AiConversationOptions>>().Value;

        if (!settings.Enabled || !settings.StreamingEnabled)
        {
            return FeatureUnavailable();
        }

        var scope = await Resolve<AiConversationScopeResolver>()
            .ResolveAsync(ct);

        if (!AccountSessionAuthenticatedContext.TryGetSessionId(
                HttpContext, out var sessionId))
        {
            return Unauthorized();
        }

        var authorizationGuard =
            new AiStreamingAuthorizationGuard(
                Resolve<AiConversationStreamingAuthorizationService>(),
                scope,
                conversationId,
                Resolve<TimeProvider>(),
                Resolve<AiStreamingSessionAuthorizationService>(),
                sessionId);

        try
        {
            await authorizationGuard.ValidateAsync(
                ct, force: true);
        }
        catch (AiStreamingAuthorizationException)
        {
            return NotFound();
        }

        using var generationCancellation =
            CancellationTokenSource.CreateLinkedTokenSource(ct);

        using var monitoringCancellation =
            CancellationTokenSource.CreateLinkedTokenSource(ct);

        var monitoringTask =
            Resolve<AiStreamingAuthorizationMonitor>()
                .MonitorAsync(
                    scope,
                    conversationId,
                    sessionId,
                    generationCancellation,
                    monitoringCancellation.Token);

        Response.ContentType =
            "application/x-ndjson; charset=utf-8";

        Response.Headers.CacheControl = "no-store, no-transform";

        HttpContext.Features
            .Get<IHttpResponseBodyFeature>()
            ?.DisableBuffering();

        try
        {
            var result =
                await Resolve<AiConversationGenerationService>()
                    .GenerateAsync(
                        scope,
                        conversationId,
                        request,
                        generationCancellation.Token,
                        async (content, token) =>
                        {
                            await authorizationGuard
                                .ValidateAsync(token);

                            await WriteStreamEventAsync(
                                new
                                {
                                    type = "delta",
                                    content
                                },
                                token);
                        },
                        beforePersistence: token =>
                            authorizationGuard.ValidateAsync(
                                token, force: true));

            if (result.Status ==
                    AiConversationGenerationStatus.Completed &&
                result.Turn is not null)
            {
                await authorizationGuard.ValidateAsync(ct, force: true);

                await WriteStreamEventAsync(
                    new
                    {
                        type = "completed",
                        turn = result.Turn
                    },
                    ct);
            }
            else
            {
                await WriteStreamEventAsync(
                    new
                    {
                        type = "error",
                        code = result.Status.ToString(),
                        message = "The conversation request could not be completed."
                    },
                    ct);
            }
        }
        catch (AiGenerationQuotaExceededException)
        {
            await WriteStreamErrorAsync(
                "daily_quota_exceeded",
                "The daily AI generation limit has been reached. Try again after midnight UTC.",
                ct);
        }

        catch (OperationCanceledException)
            when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
            when (generationCancellation.IsCancellationRequested &&
                  !ct.IsCancellationRequested)
        {
            await WriteStreamErrorAsync(
                "access_revoked",
                AiStreamingErrorPresentation.GetMessage("access_revoked"),
                ct);
        }

        catch (OperationCanceledException)
        {
            await WriteStreamErrorAsync(
                "timeout",
                "The AI response timed out.",
                ct);
        }
        catch (HttpRequestException ex)
            when (ex.StatusCode == HttpStatusCode.TooManyRequests)
        {
            await WriteStreamErrorAsync(
                "rate_limited",
                "The AI service is busy. Please try again later.",
                ct);
        }
        catch (HttpRequestException)
        {
            await WriteStreamErrorAsync(
                "provider_unavailable",
                "The AI provider could not complete the request.",
                ct);
        }
        catch (AiStreamingAuthorizationException)
        {
            await WriteStreamErrorAsync(
                "access_revoked",
                "Conversation access is no longer available.",
                ct);
        }
        catch (AiProviderOutputLimitException)
        {
            await WriteStreamErrorAsync(
                "output_limit",
                AiStreamingErrorPresentation.GetMessage("output_limit"),
                ct);
        }
        catch (System.Text.DecoderFallbackException)
        {
            await WriteStreamErrorAsync(
                "invalid_response",
                AiStreamingErrorPresentation.GetMessage("invalid_response"),
                ct);
        }
        catch (AiProviderStreamException)
        {
            await WriteStreamErrorAsync(
                "incomplete_response",
                "The AI response was interrupted.",
                ct);
        }
        catch (JsonException)
        {
            await WriteStreamErrorAsync(
                "invalid_response",
                "The AI provider returned an invalid response.",
                ct);
        }

        finally
        {
            await monitoringCancellation.CancelAsync();

            try
            {
                await monitoringTask;
            }
            catch (Exception exception)
            {
                Resolve<Microsoft.Extensions.Logging.ILogger<
                    AiConversationsController>>()
                    .LogWarning(
                        "AI streaming authorization monitoring failed: {Type}",
                        exception.GetType().Name);
            }
        }

        return new EmptyResult();
    }

    private Task WriteStreamErrorAsync(
        string code,
        string message,
        CancellationToken ct)
    {
        return WriteStreamEventAsync(
            new
            {
                type = "error",
                code,
                message
            },
            ct);
    }

    private async Task WriteStreamEventAsync<T>(
        T value,
        CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(
            value, StreamJsonOptions);

        await Response.WriteAsync(json + "\n", ct);

        await Response.Body.FlushAsync(ct);
    }
}
