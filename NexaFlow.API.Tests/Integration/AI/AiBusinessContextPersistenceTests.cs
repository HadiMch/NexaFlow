using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiBusinessContextPersistenceTests
{
    private static async Task<Guid> AppendTurnAsync(
        AiConversationFixture fixture,
        Guid conversationId,
        string question,
        string reply,
        bool? context)
    {
        var requestId = Guid.NewGuid();

        var claim = await fixture.Claims.AcquireAsync(
            fixture.Scope,
            conversationId,
            requestId);

        Assert.Equal(
            AiConversationGenerationClaimStatus.Acquired,
            claim.Status);

        Assert.NotNull(claim.LeaseId);

        var snapshot = await fixture.Snapshots.ReadAsync(
            fixture.Scope,
            conversationId);

        Assert.NotNull(snapshot);

        var turn = await fixture.Writer.AppendAsync(
            fixture.Scope,
            snapshot,
            question,
            reply,
            "test-model",
            requestId,
            claim.LeaseId.Value,
            businessContextRequested: context);

        Assert.NotNull(turn);

        fixture.Db.ChangeTracker.Clear();

        return requestId;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ContextMetadata_IsPersistedAndReplayProtected(
        bool context)
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var conversation = await fixture.Creation.CreateAsync(
            fixture.Scope);

        Assert.NotNull(conversation);

        var requestId = await AppendTurnAsync(
            fixture,
            conversation.Id,
            "Test question",
            "Test response",
            context);

        var metadata = await fixture.Db.AiConversationMessages
            .AsNoTracking()
            .Where(message =>
                message.ConversationId == conversation.Id &&
                message.RequestId == requestId)
            .Select(message => message.BusinessContextRequested)
            .ToListAsync();

        Assert.Equal(2, metadata.Count);
        Assert.All(metadata, value => Assert.Equal(context, value));

        var matching = await fixture.Completed.FindAsync(
            fixture.Scope,
            conversation.Id,
            requestId,
            businessContextRequested: context,
            requireContextMatch: true);

        Assert.NotNull(matching);

        var mismatched = await fixture.Completed.FindAsync(
            fixture.Scope,
            conversation.Id,
            requestId,
            businessContextRequested: !context,
            requireContextMatch: true);

        Assert.Null(mismatched);
    }

    [Fact]
    public async Task LegacyContext_CannotBeReplayedAsGeneralRequest()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var conversation = await fixture.Creation.CreateAsync(
            fixture.Scope);

        Assert.NotNull(conversation);

        var requestId = await AppendTurnAsync(
            fixture,
            conversation.Id,
            "Legacy question",
            "Legacy response",
            null);

        var completed = await fixture.Completed.FindAsync(
            fixture.Scope,
            conversation.Id,
            requestId,
            businessContextRequested: false,
            requireContextMatch: true);

        Assert.Null(completed);
    }

    [Fact]
    public async Task GeneralHistory_ExcludesBusinessAndLegacyTurns()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var conversation = await fixture.Creation.CreateAsync(
            fixture.Scope);

        Assert.NotNull(conversation);

        await AppendTurnAsync(
            fixture, conversation.Id,
            "Legacy question", "Legacy response", null);

        await AppendTurnAsync(
            fixture, conversation.Id,
            "General question", "General response", false);

        await AppendTurnAsync(
            fixture, conversation.Id,
            "Business question", "Business response", true);

        var history = new AiConversationHistoryService(
            fixture.Db, fixture.Mapper);

        var general = await history.ReadAsync(
            fixture.Scope,
            conversation.Id,
            includeBusinessContext: false);

        Assert.Equal(2, general.Count);
        Assert.Equal("General question", general[0].Content);
        Assert.Equal("General response", general[1].Content);

        var business = await history.ReadAsync(
            fixture.Scope,
            conversation.Id,
            includeBusinessContext: true);

        Assert.Equal(6, business.Count);
    }

    [Fact]
    public async Task HistoryBudget_DoesNotSplitMessagePairs()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var conversation = await fixture.Creation.CreateAsync(
            fixture.Scope);

        Assert.NotNull(conversation);

        await AppendTurnAsync(
            fixture, conversation.Id,
            "Question", new string('x', 16000), false);

        var snapshot = await fixture.Snapshots.ReadAsync(
            fixture.Scope,
            conversation.Id);

        Assert.NotNull(snapshot);
        Assert.Empty(snapshot.History);
        Assert.Equal(2, snapshot.LastSequence);
    }
}
