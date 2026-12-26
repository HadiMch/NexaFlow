using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NexaFlow.API.DTOs.AI;
using NexaFlow.API.Models;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiLegacyGenerationQuotaTests
{
    [Fact]
    public async Task ExhaustedQuotaDoesNotInvokeProvider()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        fixture.Settings.MaximumDailyGenerationsPerAccount = 1;

        var completion =
            new AiGenerationUsageCompletionService(
                fixture.Db, fixture.Clock);

        var service = new AiLegacyGenerationUsageService(
            fixture.Db,
            fixture.Clock,
            fixture.Configuration,
            completion,
            NullLogger<AiLegacyGenerationUsageService>.Instance);

        var providerCalls = 0;

        Task<AiChatResponseDto> Generate(
            CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            providerCalls++;

            return Task.FromResult(new AiChatResponseDto
            {
                Reply = "Verified test response",
                ProviderModel = "test-model",
                PromptTokens = 30,
                CompletionTokens = 15
            });
        }

        var first = await service.GenerateAsync(
            fixture.Scope,
            Generate,
            CancellationToken.None);

        Assert.NotNull(first);

        await Assert.ThrowsAsync<
            AiGenerationQuotaExceededException>(
            () => service.GenerateAsync(
                fixture.Scope,
                Generate,
                CancellationToken.None));

        Assert.Equal(1, providerCalls);

        var usage = await fixture.Db.Set<AiGenerationUsage>()
            .AsNoTracking()
            .SingleAsync(item =>
                item.UserId == fixture.Scope.UserId);

        Assert.Equal("Completed", usage.Status);
        Assert.Equal(30, usage.PromptTokens);
        Assert.Equal(15, usage.CompletionTokens);
    }
}
