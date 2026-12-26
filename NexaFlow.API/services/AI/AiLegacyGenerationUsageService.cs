using Microsoft.Extensions.Options;
using NexaFlow.API.Data;
using NexaFlow.API.DTOs.AI;
using NexaFlow.API.Options;

namespace NexaFlow.API.Services.AI;

public sealed class AiLegacyGenerationUsageService(
    AppDbContext db,
    TimeProvider clock,
    IOptions<AiConversationOptions> options,
    AiGenerationUsageCompletionService completion,
    ILogger<AiLegacyGenerationUsageService> logger)
{
    public async Task<AiChatResponseDto?> GenerateAsync(
        AiConversationScope scope,
        Func<CancellationToken, Task<AiChatResponseDto>> generate,
        CancellationToken ct)
    {
        var leaseId = Guid.NewGuid();
        var requestId = Guid.NewGuid();

        var reserved = await new AiConversationMutationTransaction(db)
            .ExecuteAsync(
                scope,
                async () =>
                {
                    var reservation =
                        new AiGenerationUsageReservationService(
                            db, clock, options);

                    if (!await reservation.TryReserveAsync(
                            scope,
                            Guid.Empty,
                            requestId,
                            leaseId,
                            false,
                            ct))
                    {
                        throw new AiGenerationQuotaExceededException();
                    }

                    await db.SaveChangesAsync(ct);
                    return true;
                },
                false,
                ct);

        if (!reserved)
        {
            return null;
        }

        using var timeout =
            CancellationTokenSource.CreateLinkedTokenSource(ct);

        timeout.CancelAfter(TimeSpan.FromSeconds(
            options.Value.GenerationTimeoutSeconds));

        var status = "Failed";
        AiChatResponseDto? result = null;

        try
        {
            result = await generate(timeout.Token);
            timeout.Token.ThrowIfCancellationRequested();
            status = "Completed";
            return result;
        }
        catch (OperationCanceledException)
        {
            status = "Cancelled";
            throw;
        }
        finally
        {
            using var cleanup = new CancellationTokenSource(
                TimeSpan.FromSeconds(10));

            try
            {
                await completion.CompleteAsync(
                    scope, leaseId, status,
                    result?.ProviderModel,
                    result?.PromptTokens,
                    result?.CompletionTokens,
                    cleanup.Token);
            }
            catch (Exception)
            {
                logger.LogWarning(
                    "Temporary AI usage completion failed.");
            }
        }
    }
}
