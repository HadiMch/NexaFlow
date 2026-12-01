using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationIssuanceValidationTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid")]
    [InlineData("recipient@example.com\n")]
    public async Task InvalidRecipient_CreatesNoInvitation(
        string? email)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("issuance-invalid");
        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var service = new WorkspaceInvitationIssuanceTestHelper()
            .CreateService(fixture.Db);

        var result = await service.IssueAsync(
            workspace.Id, owner.Id, email);

        Assert.Equal(
            WorkspaceInvitationIssuanceResult.InvalidRequest,
            result);

        Assert.False(await fixture.Db.WorkspaceInvitations
            .AnyAsync(item =>
                item.WorkspaceId == workspace.Id));
    }
}
