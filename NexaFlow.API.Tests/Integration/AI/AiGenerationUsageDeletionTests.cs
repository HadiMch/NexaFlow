using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiGenerationUsageDeletionTests
{
    [Fact]
    public async Task ConversationDeletionPreservesUsageAccounting()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var now = fixture.Clock.GetUtcNow().UtcDateTime;

        var conversation = new AiConversation
        {
            Id = Guid.NewGuid(),
            UserId = fixture.Scope.UserId,
            WorkspaceId = fixture.Scope.WorkspaceId,
            Title = "Usage retention test",
            CreatedAt = now,
            UpdatedAt = now
        };

        fixture.Db.AiConversations.Add(conversation);

        var usage = new AiGenerationUsage
        {
            UserId = fixture.Scope.UserId,
            WorkspaceId = fixture.Scope.WorkspaceId,
            ConversationId = conversation.Id,
            RequestId = Guid.NewGuid(),
            LeaseId = Guid.NewGuid(),
            StartedAt = now,
            CompletedAt = now,
            Status = "Completed"
        };

        fixture.Db.Set<AiGenerationUsage>().Add(usage);

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        Assert.Equal(1, await fixture.Db.AiConversations
            .Where(item => item.Id == conversation.Id)
            .ExecuteDeleteAsync());

        Assert.True(await fixture.Db.Set<AiGenerationUsage>()
            .AnyAsync(item => item.Id == usage.Id));
    }
}
