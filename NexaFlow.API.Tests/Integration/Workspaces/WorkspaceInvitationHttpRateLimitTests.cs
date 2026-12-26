using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceInvitationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationHttpRateLimitTests
{
    [Theory]
    [InlineData("issuance", 10)]
    [InlineData("response", 15)]
    [InlineData("preview", 30)]
    [InlineData("management", 60)]
    public async Task ExceedingAllowance_IsRateLimitedPerAccount(
        string operation,
        int permitLimit)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "invitation-rate-owner");

        var other = await fixture.CreateUserAsync(
            "invitation-rate-other");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        var csrf = await LoginAsync(fixture, owner.Email!);

        var invitationId = Guid.NewGuid();

        Task<HttpResponseMessage> SendAsync(string token)
        {
            return operation switch
            {
                "issuance" => IssueAsync(
                    fixture, workspace.Id, "invalid-email", token),

                "response" => RespondAsync(
                    fixture, invitationId,
                    "invalid-token", true, token),

                "preview" => fixture.PostWithCsrfAsync(
                    $"/api/workspace-invitations/{invitationId}/preview",
                    token,
                    new { Token = "invalid-token" }),

                _ => fixture.Client.GetAsync(
                    $"/api/workspaces/{workspace.Id}/invitations?limit=101")
            };
        }

        for (var attempt = 0; attempt < permitLimit; attempt++)
        {
            using var response = await SendAsync(csrf);

            Assert.Equal(
                HttpStatusCode.BadRequest,
                response.StatusCode);
        }

        using var blocked = await SendAsync(csrf);

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            blocked.StatusCode);

        using var session = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, session.StatusCode);

        var otherCsrf = await LoginAsync(fixture, other.Email!);

        using var independent = await SendAsync(otherCsrf);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            independent.StatusCode);

        Assert.False(await fixture.Db.WorkspaceInvitations
            .AnyAsync(item =>
                item.WorkspaceId == workspace.Id));

        Assert.Empty(fixture.EmailSender.Messages);
    }
}
