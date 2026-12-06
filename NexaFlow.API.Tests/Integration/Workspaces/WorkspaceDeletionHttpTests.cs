using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceDeletionHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceDeletionHttpTests
{
    [Fact]
    public async Task Owner_CanRequestDeletion_ThroughHttp()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("deletion-http-owner");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await RequestAsync(
            fixture, workspace.Id, csrf);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);

        var body = await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(body);

        var root = document.RootElement;

        Assert.Equal(
            workspace.Id,
            root.GetProperty("workspaceId").GetGuid());

        var requestedAt = root
            .GetProperty("deletionRequestedAt")
            .GetDateTime();

        var purgeAt = root
            .GetProperty("purgeEligibleAt")
            .GetDateTime();

        Assert.Equal(TimeSpan.FromDays(30), purgeAt - requestedAt);

        var stored = await fixture.Db.Workspaces
            .AsNoTracking()
            .SingleAsync(item => item.Id == workspace.Id);

        Assert.Equal(
            WorkspaceLifecycleStatus.PendingDeletion,
            stored.LifecycleStatus);

        Assert.Equal(owner.Id, stored.DeletionRequestedByUserId);
        Assert.Equal(
            requestedAt.Ticks / 10,
            stored.DeletionRequestedAt!.Value.Ticks / 10);

        Assert.Equal(
            purgeAt.Ticks / 10,
            stored.PurgeEligibleAt!.Value.Ticks / 10);
    }
}
