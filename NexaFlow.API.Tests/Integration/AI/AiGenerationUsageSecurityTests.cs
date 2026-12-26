using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiGenerationUsageSecurityTests
{
    [Fact]
    public async Task CompletionCannotBeOverwrittenOrCrossScope()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var usage = new AiGenerationUsage
        {
            UserId = fixture.Scope.UserId,
            WorkspaceId = fixture.Scope.WorkspaceId,
            ConversationId = Guid.NewGuid(),
            RequestId = Guid.NewGuid(),
            LeaseId = Guid.NewGuid(),
            StartedAt = fixture.Clock.GetUtcNow().UtcDateTime
        };

        fixture.Db.Set<AiGenerationUsage>().Add(usage);

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var service = new AiGenerationUsageCompletionService(
            fixture.Db, fixture.Clock);

        var foreignAccount = new AiConversationScope(
            Guid.NewGuid().ToString("N"),
            fixture.Scope.WorkspaceId);

        var foreignWorkspace = new AiConversationScope(
            fixture.Scope.UserId,
            Guid.NewGuid());

        Assert.False(await service.CompleteAsync(
            foreignAccount, usage.LeaseId,
            "Completed", "test-model", 1, 1));

        Assert.False(await service.CompleteAsync(
            foreignWorkspace, usage.LeaseId,
            "Completed", "test-model", 1, 1));

        Assert.True(await service.CompleteAsync(
            fixture.Scope, usage.LeaseId,
            "Completed", "test-model", 120, 80));

        Assert.False(await service.CompleteAsync(
            fixture.Scope, usage.LeaseId,
            "Failed", null, null, null));

        var stored = await fixture.Db.Set<AiGenerationUsage>()
            .AsNoTracking()
            .SingleAsync(item => item.Id == usage.Id);

        Assert.Equal("Completed", stored.Status);
        Assert.Equal(120, stored.PromptTokens);
        Assert.Equal(80, stored.CompletionTokens);
    }
}
