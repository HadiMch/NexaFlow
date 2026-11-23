using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Workspaces;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceMemberRoleSuccessTests
{
    [Theory]
    [InlineData(WorkspaceRole.Member, WorkspaceRole.Admin)]
    [InlineData(WorkspaceRole.Admin, WorkspaceRole.Member)]
    public async Task Owner_CanChangeMemberRole(
        WorkspaceRole initialRole,
        WorkspaceRole newRole)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("role-owner");
        var target = await fixture.CreateUserAsync("role-target");
        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        await AddMemberAsync(
            fixture, workspace.Id, target.Id, initialRole);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await PatchRoleAsync(
            fixture, workspace.Id, target.Id, csrf,
            newRole.ToString());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content
            .ReadFromJsonAsync<WorkspaceMemberResponseDto>();

        Assert.NotNull(result);
        Assert.Equal(target.Id, result.UserId);
        Assert.Equal(newRole.ToString(), result.Role);

        Assert.Equal(
            newRole,
            await ReadRoleAsync(fixture, workspace.Id, target.Id));
    }
}
