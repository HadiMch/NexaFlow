using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationPaginationTests
{
    [Fact]
    public async Task Pagination_ReturnsAllInvitationsWithoutOverlap()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "pagination-owner");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var helper = new WorkspaceInvitationResponseTestHelper();
        var expected = new HashSet<Guid>();

        for (var index = 0; index < 105; index++)
        {
            var (invitation, _, _) = helper.AddInvitation(
                fixture.Db,
                workspace.Id,
                owner.Id,
                $"pagination-{index}@example.com");

            expected.Add(invitation.Id);
        }

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var service = new WorkspaceInvitationReadService(
            fixture.Db,
            new WorkspaceInvitationEligibilityService(fixture.Db),
            helper.Clock.Clock);

        var first = await service.GetAsync(
            workspace.Id, owner.Id, limit: 100);

        var second = await service.GetAsync(
            workspace.Id, owner.Id, limit: 100, offset: 100);

        var empty = await service.GetAsync(
            workspace.Id, owner.Id, limit: 100, offset: 200);

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.NotNull(empty);

        Assert.Equal(100, first.Count);
        Assert.Equal(5, second.Count);
        Assert.Empty(empty);

        Assert.Empty(first.Select(item => item.Id)
            .Intersect(second.Select(item => item.Id)));

        var actual = first.Concat(second)
            .Select(item => item.Id)
            .ToHashSet();

        Assert.True(expected.SetEquals(actual));

        var repeated = await service.GetAsync(
            workspace.Id, owner.Id, limit: 100, offset: 100);

        Assert.NotNull(repeated);

        Assert.Equal(
            second.Select(item => item.Id),
            repeated.Select(item => item.Id));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(100001)]
    public async Task Pagination_RejectsInvalidOffsets(int offset)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "invalid-pagination-owner");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var service = new WorkspaceInvitationReadService(
            fixture.Db,
            new WorkspaceInvitationEligibilityService(fixture.Db),
            TimeProvider.System);

        Assert.Null(await service.GetAsync(
            workspace.Id, owner.Id, offset: offset));
    }

    [Fact]
    public async Task Pagination_DoesNotBypassOwnerAuthorization()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "pagination-security-owner");

        var outsider = await fixture.CreateUserAsync(
            "pagination-security-outsider");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var service = new WorkspaceInvitationReadService(
            fixture.Db,
            new WorkspaceInvitationEligibilityService(fixture.Db),
            TimeProvider.System);

        Assert.Null(await service.GetAsync(
            workspace.Id,
            outsider.Id,
            limit: 100,
            offset: 100));
    }
}
