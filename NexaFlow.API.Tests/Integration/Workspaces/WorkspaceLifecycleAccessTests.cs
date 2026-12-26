using System.Security.Claims;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Security;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceLifecycleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceLifecycleAccessTests
{
    [Theory]
    [InlineData(WorkspaceRole.Member)]
    [InlineData(WorkspaceRole.Admin)]
    [InlineData(WorkspaceRole.Owner)]
    public async Task PendingWorkspace_RejectsEveryRole(
        WorkspaceRole role)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("lifecycle-access");
        var workspace = await fixture.CreateWorkspaceAsync(user);

        await SetRoleAsync(
            fixture, workspace.Id, user.Id, role);

        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(
                new[]
                {
                    new Claim(
                        ClaimTypes.NameIdentifier, user.Id)
                },
                "LifecycleTest"));

        var service = new WorkspaceAccessService(fixture.Db);

        Assert.True(await service.HasAccessAsync(
            principal, workspace.Id, WorkspaceRole.Member));

        await MarkPendingAsync(
            fixture, workspace.Id, user.Id);

        Assert.False(await service.HasAccessAsync(
            principal, workspace.Id, WorkspaceRole.Member));
    }

    [Fact]
    public async Task PendingWorkspace_DoesNotBlockAnotherWorkspace()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("lifecycle-isolation");

        var first = await fixture.CreateWorkspaceAsync(user);
        var second = await fixture.CreateWorkspaceAsync(user);

        await MarkPendingAsync(
            fixture, first.Id, user.Id);

        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(
                new[]
                {
                    new Claim(
                        ClaimTypes.NameIdentifier, user.Id)
                },
                "LifecycleTest"));

        var service = new WorkspaceAccessService(fixture.Db);

        Assert.False(await service.HasAccessAsync(
            principal, first.Id));

        Assert.True(await service.HasAccessAsync(
            principal, second.Id));
    }
}
