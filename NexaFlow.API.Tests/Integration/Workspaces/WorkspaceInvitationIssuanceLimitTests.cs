using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationIssuanceLimitTests
{
    [Fact]
    public async Task ImmediateResend_IsSuppressed()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("issuance-cooldown");
        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var service = new WorkspaceInvitationIssuanceTestHelper()
            .CreateService(fixture.Db);

        var first = await service.IssueAsync(
            workspace.Id, owner.Id, "member@example.com");

        var second = await service.IssueAsync(
            workspace.Id, owner.Id, "MEMBER@example.com");

        Assert.Equal(
            WorkspaceInvitationIssuanceResult.Created, first);

        Assert.Equal(
            WorkspaceInvitationIssuanceResult.Suppressed, second);

        Assert.Equal(1, await fixture.Db.WorkspaceInvitations
            .CountAsync(item =>
                item.WorkspaceId == workspace.Id));
    }

    [Fact]
    public async Task PendingCapacity_CannotBeExceeded()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("issuance-capacity");
        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var service = new WorkspaceInvitationIssuanceTestHelper()
            .CreateService(fixture.Db, maximumPending: 2);

        for (var index = 0; index < 2; index++)
        {
            var result = await service.IssueAsync(
                workspace.Id,
                owner.Id,
                $"recipient{index}@example.com");

            Assert.Equal(
                WorkspaceInvitationIssuanceResult.Created,
                result);
        }

        var overflow = await service.IssueAsync(
            workspace.Id,
            owner.Id,
            "overflow@example.com");

        Assert.Equal(
            WorkspaceInvitationIssuanceResult.Suppressed,
            overflow);

        Assert.Equal(2, await fixture.Db.WorkspaceInvitations
            .CountAsync(item =>
                item.WorkspaceId == workspace.Id));
    }

    [Fact]
    public async Task ExpiredInvitations_DoNotConsumeCapacity()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("issuance-expired");
        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var expired = CreateInvitation(
            workspace.Id, owner.Id, "expired@example.com");

        expired.CreatedAt = DateTime.UtcNow.AddDays(-2);
        expired.ExpiresAt = DateTime.UtcNow.AddDays(-1);

        fixture.Db.WorkspaceInvitations.Add(expired);
        await fixture.Db.SaveChangesAsync();

        var service = new WorkspaceInvitationIssuanceTestHelper()
            .CreateService(fixture.Db, maximumPending: 1);

        var result = await service.IssueAsync(
            workspace.Id,
            owner.Id,
            "new@example.com");

        Assert.Equal(
            WorkspaceInvitationIssuanceResult.Created,
            result);
    }
}
