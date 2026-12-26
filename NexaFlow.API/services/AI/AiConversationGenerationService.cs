using Microsoft.Extensions.Options;
using NexaFlow.API.DTOs.AI;
using NexaFlow.API.Options;
using NexaFlow.API.Services;

namespace NexaFlow.API.Services.AI;

public sealed class AiConversationGenerationService(
    AiConversationGenerationClaimService claims,
    AiConversationGenerationReleaseService release,
    AiConversationCompletedRequestService completedRequests,
    AiConversationSnapshotService snapshots,
    AiConversationTurnWriter writer,
    AiAssistantService assistant,
    AiGenerationUsageCompletionService usageCompletion,
    IOptions<AiConversationOptions> options,
    ILogger<AiConversationGenerationService> logger)
{
    public async Task<AiConversationGenerationResult> GenerateAsync(
        AiConversationScope scope,
        Guid conversationId,
        AiConversationSendRequestDto request,
        CancellationToken ct = default,
        Func<string, CancellationToken, Task>? onContent = null,
        Func<CancellationToken, Task>? beforePersistence = null)
    {
        if (!options.Value.Enabled)
        {
            return new(
                AiConversationGenerationStatus.Disabled);
        }

        if (request.IncludeBusinessContext &&
            !options.Value.BusinessContextEnabled)
        {
            return new(
                AiConversationGenerationStatus.InvalidRequest);
        }

        var question =
            AiConversationMessageValidator.NormalizeUserMessage(
                request.Message);

        if (question is null ||
            conversationId == Guid.Empty ||
            request.RequestId == Guid.Empty)
        {
            return new(
                AiConversationGenerationStatus.InvalidRequest);
        }

        var claim = await claims.AcquireAsync(
            scope,
            conversationId,
            request.RequestId,
            ct, request.IncludeBusinessContext);

        switch (claim.Status)
        {
            case AiConversationGenerationClaimStatus.NotFound:
                return new(
                    AiConversationGenerationStatus.NotFound);

            case AiConversationGenerationClaimStatus.Busy:
                return new(
                    AiConversationGenerationStatus.Busy);

            case AiConversationGenerationClaimStatus.CapacityReached:
                return new(
                    AiConversationGenerationStatus.CapacityReached);

            case AiConversationGenerationClaimStatus.AlreadyCompleted:
                return await RetrieveCompletedAsync(
                    scope,
                    conversationId,
                    request.RequestId,
                    question,
                    ct, request.IncludeBusinessContext);
        }

        if (claim.Status !=
                AiConversationGenerationClaimStatus.Acquired ||
            claim.LeaseId is not Guid leaseId)
        {
            return new(
                AiConversationGenerationStatus.Conflict);
        }

        using var timeout =
            CancellationTokenSource.CreateLinkedTokenSource(ct);

        timeout.CancelAfter(
            TimeSpan.FromSeconds(
                options.Value.GenerationTimeoutSeconds));

        var token = timeout.Token;

        var usageStatus = "Failed";
        string? actualModel = null;
        int? promptTokens = null;
        int? completionTokens = null;

        try
        {
            var snapshot = await snapshots.ReadAsync(
                scope, conversationId, token, request.IncludeBusinessContext);

            if (snapshot is null)
            {
                return new(
                    AiConversationGenerationStatus.Conflict);
            }

            string rawReply;


            if (onContent is null)
            {
                var response = await assistant.AskAsync(
                    question,
                    snapshot.History,
                    token, request.IncludeBusinessContext);

                rawReply = response.Reply;
                actualModel = response.ProviderModel;
                promptTokens = response.PromptTokens;
                completionTokens = response.CompletionTokens;
            }
            else
            {
                var buffer = new System.Text.StringBuilder();

                var completed = false;

                await foreach (var item in
                    assistant.AskStreamAsync(
                        question,
                        snapshot.History,
                        token, request.IncludeBusinessContext))
                {
                    token.ThrowIfCancellationRequested();

                    if (item.Type ==
                        AiProviderStreamEventType.Content)
                    {
                        if (completed ||
                            string.IsNullOrEmpty(item.Content))
                        {
                            throw new AiProviderStreamException(
                                "Invalid response sequence.");
                        }

                        if (buffer.Length + item.Content.Length >
                            AiProviderStreamLimits.MaximumResponseCharacters)
                        {
                            throw new AiProviderStreamException(
                                "Response length limit exceeded.");
                        }

                        buffer.Append(item.Content);

                        await onContent(item.Content, token);
                    }
                    else if (item.Type ==
                        AiProviderStreamEventType.Completed)
                    {
                        if (completed ||
                            item.FinishReason is not ("stop" or "length"))
                        {
                            throw new AiProviderStreamException(
                                "Invalid provider completion event.");
                        }

                        actualModel = item.Model;
                        promptTokens = item.PromptTokens;
                        completionTokens = item.CompletionTokens;

                        if (item.FinishReason == "length")
                        {
                            throw new AiProviderOutputLimitException();
                        }

                        completed = true;
                        actualModel = item.Model;
                    }
                }

                if (!completed)
                {
                    throw new AiProviderStreamException(
                        "The AI response did not complete.");
                }

                rawReply = buffer.ToString();
            }

            token.ThrowIfCancellationRequested();

            var reply =
                AiConversationMessageValidator
                    .NormalizeAssistantMessage(rawReply);

            if (reply is null)
            {
                throw new InvalidOperationException(
                    "The AI provider returned an invalid response.");
            }

            if (beforePersistence is not null)
            {
                await beforePersistence(token);
            }

            token.ThrowIfCancellationRequested();

            var turn = await writer.AppendAsync(
                scope,
                snapshot,
                question,
                reply,
                actualModel,
                request.RequestId,
                leaseId,
                token, request.IncludeBusinessContext);

            if (turn is null)
            {
                return new(
                    AiConversationGenerationStatus.Conflict);
            }

            usageStatus = "Completed";
            return new(
                AiConversationGenerationStatus.Completed,
                turn);
        }
        catch (OperationCanceledException)
        {
            usageStatus = "Cancelled";
            throw;
        }

        finally
        {
            using var cleanup =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(10));
            try
            {
                await usageCompletion.CompleteAsync(
                    scope,
                    leaseId,
                    usageStatus,
                    actualModel,
                    promptTokens,
                    completionTokens,
                    cleanup.Token);
            }
            catch (Exception)
            {
                logger.LogWarning(
                    "AI usage completion failed. Recovery will apply.");
            }



            try
            {
                using var releaseCleanup = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                await release.ReleaseAsync(
                    scope,
                    conversationId,
                    request.RequestId,
                    leaseId,
                    releaseCleanup.Token);
            }
            catch (Exception)
            {
                logger.LogWarning(
                    "AI generation lease cleanup failed. Expiration recovery will apply.");
            }
        }
    }

    private async Task<AiConversationGenerationResult>
        RetrieveCompletedAsync(
            AiConversationScope scope,
            Guid conversationId,
            Guid requestId,
            string question,
            CancellationToken ct, bool businessContextRequested)
    {
        var completed = await completedRequests.FindAsync(
            scope,
            conversationId,
            requestId,
            ct, businessContextRequested, requireContextMatch: true);

        if (completed is null ||
            !AiConversationRetryValidator.Matches(
                completed, question))
        {
            return new(
                AiConversationGenerationStatus.Conflict);
        }

        return new(
            AiConversationGenerationStatus.Completed,
            completed);
    }
}
