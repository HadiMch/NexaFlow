using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.AI;
using NexaFlow.API.Models;
using NexaFlow.API.Services.AI;

namespace NexaFlow.API.Tests.Integration.AI;

public sealed class AiConversationIsolationTests
{
    [Fact]
    public async Task AnotherWorkspaceMember_CannotAccessPrivateConversation()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var created = await fixture.Creation.CreateAsync(fixture.Scope);

        Assert.NotNull(created);

        var userId = Guid.NewGuid().ToString("N");

        fixture.Db.Users.Add(new ApplicationUser
        {
            Id = userId,
            UserName = $"ai-isolation-{userId}",
            Email = $"{userId}@example.com",
            IsActive = true
        });

        fixture.Db.WorkspaceMemberships.Add(new WorkspaceMembership
        {
            UserId = userId,
            WorkspaceId = fixture.Scope.WorkspaceId,
            Role = WorkspaceRole.Admin
        });

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        try
        {
            var foreign = fixture.Scope with { UserId = userId };

            Assert.Null(await fixture.Reader.GetAsync(
                foreign, created.Id));

            var page = await fixture.Reader.ListAsync(
                foreign, new AiConversationListRequestDto());

            Assert.Empty(page.Items);

            Assert.False(await fixture.Management.RenameAsync(
                foreign, created.Id, "Unauthorized rename"));

            Assert.False(await fixture.Management.DeleteAsync(
                foreign, created.Id));

            var claim = await fixture.Claims.AcquireAsync(
                foreign, created.Id, Guid.NewGuid());

            Assert.Equal(
                AiConversationGenerationClaimStatus.NotFound,
                claim.Status);
        }
        finally
        {
            await fixture.Db.WorkspaceMemberships
                .Where(item => item.UserId == userId)
                .ExecuteDeleteAsync();

            await fixture.Db.Users
                .Where(item => item.Id == userId)
                .ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task ForeignWorkspace_CannotAccessConversation()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var created = await fixture.Creation.CreateAsync(fixture.Scope);

        Assert.NotNull(created);

        var foreign = fixture.Scope with
        {
            WorkspaceId = Guid.NewGuid()
        };

        Assert.Null(await fixture.Reader.GetAsync(
            foreign, created.Id));

        Assert.False(await fixture.Management.DeleteAsync(
            foreign, created.Id));
    }

    [Fact]
    public async Task RemovedMember_LosesConversationAccess()
    {
        await using var fixture =
            await AiConversationFixture.CreateAsync();

        var created = await fixture.Creation.CreateAsync(fixture.Scope);

        Assert.NotNull(created);

        await fixture.Db.WorkspaceMemberships
            .Where(item =>
                item.UserId == fixture.Scope.UserId &&
                item.WorkspaceId == fixture.Scope.WorkspaceId)
            .ExecuteDeleteAsync();

        Assert.Null(await fixture.Reader.GetAsync(
            fixture.Scope, created.Id));

        Assert.Null(await fixture.Creation.CreateAsync(
            fixture.Scope));

        Assert.False(await fixture.Management.DeleteAsync(
            fixture.Scope, created.Id));
    }
}
