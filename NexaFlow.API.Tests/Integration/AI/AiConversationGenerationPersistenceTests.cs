using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiConversationGenerationPersistenceTests
{
    [Fact]
    public async Task GenerationClaim_BlocksSecondRequest()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var conversation = await fixture.Creation.CreateAsync(
            fixture.Scope);

        Assert.NotNull(conversation);

        var first = await fixture.Claims.AcquireAsync(
            fixture.Scope, conversation.Id, Guid.NewGuid());

        var second = await fixture.Claims.AcquireAsync(
            fixture.Scope, conversation.Id, Guid.NewGuid());

        Assert.Equal(
            AiConversationGenerationClaimStatus.Acquired,
            first.Status);

        Assert.Equal(
            AiConversationGenerationClaimStatus.Busy,
            second.Status);
    }

    [Fact]
    public async Task CompletedTurn_StoresEncryptedContent()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var conversation = await fixture.Creation.CreateAsync(
            fixture.Scope);

        Assert.NotNull(conversation);

        var requestId = Guid.NewGuid();

        var claim = await fixture.Claims.AcquireAsync(
            fixture.Scope, conversation.Id, requestId);

        Assert.NotNull(claim.LeaseId);

        var snapshot = await fixture.Snapshots.ReadAsync(
            fixture.Scope, conversation.Id);

        Assert.NotNull(snapshot);

        const string question = "Analyze confidential inventory";
        const string answer = "Your authorized inventory summary";

        var turn = await fixture.Writer.AppendAsync(
            fixture.Scope,
            snapshot,
            question,
            answer,
            "test-model",
            requestId,
            claim.LeaseId.Value, businessContextRequested: false);

        Assert.NotNull(turn);

        Assert.Equal(question, turn.UserMessage.Content);
        Assert.Equal(answer, turn.AssistantMessage.Content);

        var stored = await fixture.Db.AiConversationMessages
            .AsNoTracking()
            .Where(item => item.ConversationId == conversation.Id)
            .OrderBy(item => item.Sequence)
            .ToListAsync();

        Assert.Equal(2, stored.Count);

        Assert.DoesNotContain(question, stored[0].Content);
        Assert.DoesNotContain(answer, stored[1].Content);

        var completed = await fixture.Completed.FindAsync(
            fixture.Scope, conversation.Id, requestId);

        Assert.NotNull(completed);

        Assert.Equal(
            turn.AssistantMessage.Id,
            completed.AssistantMessage.Id);

        var retry = await fixture.Claims.AcquireAsync(
            fixture.Scope, conversation.Id, requestId);

        Assert.Equal(
            AiConversationGenerationClaimStatus.AlreadyCompleted,
            retry.Status);
    }

    [Fact]
    public async Task IncorrectLease_CannotPersistMessages()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var conversation = await fixture.Creation.CreateAsync(
            fixture.Scope);

        Assert.NotNull(conversation);

        var requestId = Guid.NewGuid();

        await fixture.Claims.AcquireAsync(
            fixture.Scope, conversation.Id, requestId);

        var snapshot = await fixture.Snapshots.ReadAsync(
            fixture.Scope, conversation.Id);

        Assert.NotNull(snapshot);

        var turn = await fixture.Writer.AppendAsync(
            fixture.Scope,
            snapshot,
            "Question",
            "Answer",
            null,
            requestId,
            Guid.NewGuid(), businessContextRequested: false);

        Assert.Null(turn);

        Assert.False(await fixture.Db.AiConversationMessages
            .AnyAsync(item =>
                item.ConversationId == conversation.Id));
    }
}
