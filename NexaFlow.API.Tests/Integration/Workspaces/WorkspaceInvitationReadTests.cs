using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationReadTests
{
    [Fact]
    public async Task Listing_ReturnsCorrectStatusesAndPrioritizesPending()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("listing-owner");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var helper = new WorkspaceInvitationResponseTestHelper();

        var statuses = new[]
        {
            "Pending", "Accepted", "Declined", "Revoked", "Expired"
        };

        var expected = new Dictionary<Guid, string>();

        foreach (var status in statuses)
        {
            var (invitation, _, _) = helper.AddInvitation(
                fixture.Db,
                workspace.Id,
                owner.Id,
                $"{status.ToLowerInvariant()}@example.com");

            switch (status)
            {
                case "Accepted":
                    invitation.AcceptedAt = helper.Clock.Now;
                    invitation.AcceptedByUserId = owner.Id;
                    break;

                case "Declined":
                    invitation.DeclinedAt = helper.Clock.Now;
                    break;

                case "Revoked":
                    invitation.RevokedAt = helper.Clock.Now;
                    break;

                case "Expired":
                    invitation.ExpiresAt = helper.Clock.Now;
                    break;
            }

            expected.Add(invitation.Id, status);
        }

        await fixture.Db.SaveChangesAsync();
        fixture.Db.ChangeTracker.Clear();

        var service = new WorkspaceInvitationReadService(
            fixture.Db,
            new WorkspaceInvitationEligibilityService(fixture.Db),
            helper.Clock.Clock);

        var results = await service.GetAsync(
            workspace.Id, owner.Id);

        Assert.NotNull(results);
        Assert.Equal(5, results.Count);
        Assert.Equal("Pending", results[0].Status);

        foreach (var item in results)
        {
            Assert.Equal(expected[item.Id], item.Status);
            Assert.False(string.IsNullOrWhiteSpace(
                item.RecipientEmail));
        }

        var limited = await service.GetAsync(
            workspace.Id, owner.Id, limit: 1);

        Assert.NotNull(limited);

        Assert.Equal("Pending", Assert.Single(limited).Status);

        Assert.Equal(5, await fixture.Db.WorkspaceInvitations
            .CountAsync(item =>
                item.WorkspaceId == workspace.Id));
    }
}
