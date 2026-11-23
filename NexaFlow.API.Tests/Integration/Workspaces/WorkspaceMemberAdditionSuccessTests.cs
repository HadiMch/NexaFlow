using System.Net;
using System.Net.Http.Json;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberAdditionTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceMemberAdditionSuccessTests
{
    [Fact]
    public async Task Owner_CanAddExistingActiveUser()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("add-owner");
        var target = await fixture.CreateUserAsync("add-target");

        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await PostAsync(
            fixture, workspace.Id, target.Id, csrf);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<WorkspaceMemberResponseDto>();

        Assert.NotNull(result);
        Assert.Equal(target.Id, result.UserId);
        Assert.Equal(target.Email, result.Email);
        Assert.Equal("Member", result.Role);

        Assert.Equal(
            WorkspaceRole.Member,
            await GetRoleAsync(fixture, workspace.Id, target.Id));

        Assert.Equal(
            WorkspaceRole.Owner,
            await GetRoleAsync(fixture, workspace.Id, owner.Id));
    }

    [Fact]
    public async Task OwnerRoleInjection_DoesNotElevateNewMember()
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("add-inject-owner");
        var target = await fixture.CreateUserAsync("add-inject-target");

        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await PostAsync(
            fixture, workspace.Id, target.Id, csrf, "Owner");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        Assert.Equal(
            WorkspaceRole.Member,
            await GetRoleAsync(fixture, workspace.Id, target.Id));
    }
}
