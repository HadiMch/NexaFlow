using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberAdditionTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberEmailAdditionTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceMemberEmailAdditionSuccessTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Owner_CanAddMemberByEmail(bool uppercase)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("email-add-owner");
        var target = await fixture.CreateUserAsync("email-add-target");

        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        var csrf = await LoginAsync(fixture, owner.Email!);

        var email = uppercase
            ? target.Email!.ToUpperInvariant()
            : target.Email!;

        using var response = await PostEmailAsync(
            fixture,
            workspace.Id,
            email,
            csrf,
            "Owner");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<WorkspaceMemberResponseDto>();

        Assert.NotNull(result);
        Assert.Equal(target.Id, result.UserId);
        Assert.Equal("Member", result.Role);

        Assert.Equal(
            WorkspaceRole.Member,
            await GetRoleAsync(fixture, workspace.Id, target.Id));

        Assert.Equal(
            WorkspaceRole.Owner,
            await GetRoleAsync(fixture, workspace.Id, owner.Id));
    }
}
