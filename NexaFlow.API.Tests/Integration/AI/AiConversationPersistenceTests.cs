using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.AI;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiConversationPersistenceTests
{
    [Fact]
    public async Task Creation_StoresEncryptedTitle()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var created = await fixture.Creation.CreateAsync(fixture.Scope);

        Assert.NotNull(created);
        Assert.Equal("New conversation", created.Title);

        var stored = await fixture.Db.AiConversations
            .AsNoTracking()
            .SingleAsync(item => item.Id == created.Id);

        Assert.NotEqual(created.Title, stored.Title);

        var detail = await fixture.Reader.GetAsync(
            fixture.Scope, created.Id);

        Assert.NotNull(detail);
        Assert.Equal(created.Title, detail.Title);
        Assert.Empty(detail.Messages);
    }

    [Fact]
    public async Task Rename_EncryptsAndReturnsNewTitle()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var created = await fixture.Creation.CreateAsync(fixture.Scope);

        Assert.NotNull(created);

        const string title = "Confidential revenue analysis";

        Assert.True(await fixture.Management.RenameAsync(
            fixture.Scope, created.Id, title));

        var stored = await fixture.Db.AiConversations
            .AsNoTracking()
            .SingleAsync(item => item.Id == created.Id);

        Assert.True(stored.HasCustomTitle);
        Assert.DoesNotContain(title, stored.Title);

        var detail = await fixture.Reader.GetAsync(
            fixture.Scope, created.Id);

        Assert.NotNull(detail);
        Assert.Equal(title, detail.Title);
    }

    [Fact]
    public async Task Delete_RemovesConversation()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var created = await fixture.Creation.CreateAsync(fixture.Scope);

        Assert.NotNull(created);

        Assert.True(await fixture.Management.DeleteAsync(
            fixture.Scope, created.Id));

        Assert.Null(await fixture.Reader.GetAsync(
            fixture.Scope, created.Id));
    }

    [Fact]
    public async Task Creation_EnforcesCapacity()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        fixture.Settings.MaximumConversationsPerWorkspaceAccount = 1;

        Assert.NotNull(await fixture.Creation.CreateAsync(
            fixture.Scope));

        await Assert.ThrowsAsync<AiConversationCapacityException>(
            () => fixture.Creation.CreateAsync(fixture.Scope));
    }

    [Fact]
    public async Task Search_MatchesDecryptedTitles()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var first = await fixture.Creation.CreateAsync(fixture.Scope);
        var second = await fixture.Creation.CreateAsync(fixture.Scope);

        Assert.NotNull(first);
        Assert.NotNull(second);

        Assert.True(await fixture.Management.RenameAsync(
            fixture.Scope, first.Id, "Inventory planning"));

        Assert.True(await fixture.Management.RenameAsync(
            fixture.Scope, second.Id, "Customer performance"));

        var results = await fixture.Reader.ListAsync(
            fixture.Scope,
            new AiConversationListRequestDto
            {
                Search = "INVENTORY"
            });

        var match = Assert.Single(results.Items);

        Assert.Equal(first.Id, match.Id);
        Assert.Equal("Inventory planning", match.Title);
    }
}
