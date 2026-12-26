using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceOwnershipTransferIssuanceTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspacePreferenceTests
{
    [Theory]
    [InlineData(WorkspaceRole.Member)]
    [InlineData(WorkspaceRole.Admin)]
    public async Task AuthorizedMember_CanPersistPreference(
        WorkspaceRole role)
    {
        await using var fixture = new AuthenticationTestFixture();

        var (workspace, owner, recipient) =
            await CreateParticipantsAsync(fixture);

        await fixture.Db.WorkspaceMemberships
            .Where(member =>
                member.WorkspaceId == workspace.Id &&
                member.UserId == recipient.Id)
            .ExecuteUpdateAsync(setters =>
                setters.SetProperty(member => member.Role, role));

        fixture.Db.ChangeTracker.Clear();

        var service = new WorkspacePreferenceService(fixture.Db);

        Assert.True(await service.SaveAsync(
            recipient.Id, workspace.Id));

        var saved = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(user => user.Id == recipient.Id);

        Assert.Equal(workspace.Id, saved.PreferredWorkspaceId);

        var unchangedOwner = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(user => user.Id == owner.Id);

        Assert.Null(unchangedOwner.PreferredWorkspaceId);
    }

    [Fact]
    public async Task Owner_CanPersistPreference()
    {
        await using var fixture = new AuthenticationTestFixture();

        var (workspace, owner, _) =
            await CreateParticipantsAsync(fixture);

        var service = new WorkspacePreferenceService(fixture.Db);

        Assert.True(await service.SaveAsync(
            owner.Id, workspace.Id));

        Assert.Equal(
            workspace.Id,
            await fixture.Db.Users
                .Where(user => user.Id == owner.Id)
                .Select(user => user.PreferredWorkspaceId)
                .SingleAsync());
    }

    [Fact]
    public async Task Outsider_CannotPersistUnauthorizedWorkspace()
    {
        await using var fixture = new AuthenticationTestFixture();

        var (workspace, _, _) =
            await CreateParticipantsAsync(fixture);

        var outsider = await fixture.CreateUserAsync(
            "preference-outsider");

        var service = new WorkspacePreferenceService(fixture.Db);

        Assert.False(await service.SaveAsync(
            outsider.Id, workspace.Id));

        Assert.Null(await fixture.Db.Users
            .Where(user => user.Id == outsider.Id)
            .Select(user => user.PreferredWorkspaceId)
            .SingleAsync());
    }

    [Fact]
    public async Task FormerMember_CannotPersistWorkspace()
    {
        await using var fixture = new AuthenticationTestFixture();

        var (workspace, _, recipient) =
            await CreateParticipantsAsync(fixture);

        var membership = new WorkspaceMembershipService(
            fixture.Db, TimeProvider.System);

        Assert.True(await membership.LeaveWorkspaceAsync(
            workspace.Id, recipient.Id, CancellationToken.None));

        var service = new WorkspacePreferenceService(fixture.Db);

        Assert.False(await service.SaveAsync(
            recipient.Id, workspace.Id));
    }

    [Fact]
    public async Task InvalidWorkspace_CannotReplaceValidPreference()
    {
        await using var fixture = new AuthenticationTestFixture();

        var (workspace, owner, _) =
            await CreateParticipantsAsync(fixture);

        var service = new WorkspacePreferenceService(fixture.Db);

        Assert.True(await service.SaveAsync(
            owner.Id, workspace.Id));

        Assert.False(await service.SaveAsync(
            owner.Id, Guid.Empty));

        Assert.False(await service.SaveAsync(
            owner.Id, Guid.NewGuid()));

        Assert.Equal(
            workspace.Id,
            await fixture.Db.Users
                .Where(user => user.Id == owner.Id)
                .Select(user => user.PreferredWorkspaceId)
                .SingleAsync());
    }


    [Fact]
    public async Task AuthenticationResponse_ReturnsOnlyAccessiblePreference()
    {
        await using var fixture = new AuthenticationTestFixture();

        var (workspace, _, recipient) =
            await CreateParticipantsAsync(fixture);

        var preferences = new WorkspacePreferenceService(fixture.Db);

        Assert.True(await preferences.SaveAsync(
            recipient.Id, workspace.Id));

        var account = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(user => user.Id == recipient.Id);

        var responses = new NexaFlow.API.Services.Sessions
            .AuthenticatedUserResponseService(fixture.Db);

        var before = await responses.BuildAsync(
            account, CancellationToken.None);

        Assert.Equal(workspace.Id, before.PreferredWorkspaceId);

        var membership = new WorkspaceMembershipService(
            fixture.Db, TimeProvider.System);

        Assert.True(await membership.LeaveWorkspaceAsync(
            workspace.Id, recipient.Id, CancellationToken.None));

        var after = await responses.BuildAsync(
            account, CancellationToken.None);

        Assert.Null(after.PreferredWorkspaceId);

        Assert.DoesNotContain(
            after.Workspaces,
            item => item.Id == workspace.Id);
    }
}