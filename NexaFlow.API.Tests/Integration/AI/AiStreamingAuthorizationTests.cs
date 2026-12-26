using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiStreamingAuthorizationTests
{
    [Fact]
    public async Task AuthorizedOwner_CanReceiveContent()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var conversation =
            await fixture.Creation.CreateAsync(fixture.Scope);

        Assert.NotNull(conversation);

        var authorization =
            new AiConversationStreamingAuthorizationService(
                fixture.Db);

        Assert.True(await authorization.IsAuthorizedAsync(
            fixture.Scope,
            conversation.Id));
    }

    [Fact]
    public async Task RemovedMember_CannotReceiveFurtherContent()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var conversation =
            await fixture.Creation.CreateAsync(fixture.Scope);

        Assert.NotNull(conversation);

        var authorization =
            new AiConversationStreamingAuthorizationService(
                fixture.Db);

        await fixture.Db.WorkspaceMemberships
            .Where(item =>
                item.UserId == fixture.Scope.UserId &&
                item.WorkspaceId == fixture.Scope.WorkspaceId)
            .ExecuteDeleteAsync();

        Assert.False(await authorization.IsAuthorizedAsync(
            fixture.Scope,
            conversation.Id));
    }

    [Fact]
    public async Task DeactivatedAccount_CannotReceiveContent()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var conversation =
            await fixture.Creation.CreateAsync(fixture.Scope);

        Assert.NotNull(conversation);

        await fixture.Db.Users
            .Where(user => user.Id == fixture.Scope.UserId)
            .ExecuteUpdateAsync(update =>
                update.SetProperty(
                    user => user.IsActive, false));

        var authorization =
            new AiConversationStreamingAuthorizationService(
                fixture.Db);

        Assert.False(await authorization.IsAuthorizedAsync(
            fixture.Scope,
            conversation.Id));
    }

    [Fact]
    public async Task DeletedConversation_CannotReceiveContent()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var conversation =
            await fixture.Creation.CreateAsync(fixture.Scope);

        Assert.NotNull(conversation);

        Assert.True(await fixture.Management.DeleteAsync(
            fixture.Scope, conversation.Id));

        var authorization =
            new AiConversationStreamingAuthorizationService(
                fixture.Db);

        Assert.False(await authorization.IsAuthorizedAsync(
            fixture.Scope,
            conversation.Id));
    }
}
