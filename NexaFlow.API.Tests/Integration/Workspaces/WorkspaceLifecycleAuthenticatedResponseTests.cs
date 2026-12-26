using NexaFlow.API.Services.Sessions;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces
    .WorkspaceLifecycleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceLifecycleAuthenticatedResponseTests
{
    [Fact]
    public async Task AuthenticatedResponse_ExcludesPendingWorkspace()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync("lifecycle-response");
        user.DisplayName = "Display Name Test";

        var pending = await fixture.CreateWorkspaceAsync(user);
        var active = await fixture.CreateWorkspaceAsync(user);

        await MarkPendingAsync(
            fixture, pending.Id, user.Id);

        var service =
            new AuthenticatedUserResponseService(fixture.Db);

        var response = await service.BuildAsync(
            user, CancellationToken.None);

        Assert.Equal(user.Id, response.Id);
        Assert.Equal("Display Name Test", response.DisplayName);

        Assert.DoesNotContain(
            response.Workspaces, item => item.Id == pending.Id);

        Assert.Contains(
            response.Workspaces, item => item.Id == active.Id);
    }
}
