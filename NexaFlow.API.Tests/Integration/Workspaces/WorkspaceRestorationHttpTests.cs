using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceRestorationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceRestorationHttpTests
{
    [Fact]
    public async Task Owner_CanRestoreWorkspace_ThroughHttp()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("restore-http-owner");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        await MarkPendingAsync(fixture, workspace.Id, owner.Id);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await RequestAsync(
            fixture, workspace.Id, csrf);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.Equal(
            workspace.Id,
            document.RootElement.GetProperty("workspaceId").GetGuid());

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.Workspaces
            .AsNoTracking()
            .SingleAsync(item => item.Id == workspace.Id);

        Assert.Equal(WorkspaceLifecycleStatus.Active, stored.LifecycleStatus);
        Assert.Null(stored.DeletionRequestedAt);
        Assert.Null(stored.PurgeEligibleAt);
        Assert.Null(stored.DeletionRequestedByUserId);

        Assert.True(await fixture.Db.WorkspaceMemberships.AnyAsync(
            item => item.WorkspaceId == workspace.Id &&
                    item.UserId == owner.Id));
    }
}
