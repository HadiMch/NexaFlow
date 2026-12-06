using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspacePurgeTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspacePurgeHttpAuthorizationTests
{
    private static string Endpoint(Guid workspaceId) =>
        $"/api/admin/workspaces/{workspaceId}/purge";

    private static object RequestBody() => new
    {
        Reason = "Approved permanent workspace removal"
    };

    private static async Task GrantAdministratorAsync(
        AuthenticationTestFixture fixture,
        ApplicationUser user)
    {
        var role = await fixture.Db.Roles.SingleOrDefaultAsync(
            item => item.Name == SystemRoles.Administrator ||
                    item.NormalizedName == SystemRoles.Administrator.ToUpperInvariant());

        if (role is null)
        {
            role = new IdentityRole(SystemRoles.Administrator);
            fixture.Db.Roles.Add(role);
        }

        role.Name = SystemRoles.Administrator;
        role.NormalizedName = SystemRoles.Administrator.ToUpperInvariant();

        await fixture.Db.SaveChangesAsync();

        var administrator = await fixture.Users.FindByIdAsync(user.Id);

        Assert.NotNull(administrator);

        var assignment = await fixture.Users.AddToRoleAsync(
            administrator,
            SystemRoles.Administrator);

        Assert.True(
            assignment.Succeeded,
            string.Join(", ",
                assignment.Errors.Select(error => error.Description)));
    }
    [Fact]
    public async Task AnonymousRequest_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("purge-anonymous");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await MarkPurgeEligibleAsync(
            fixture, workspace.Id, owner.Id);

        using var response = await fixture.Client.PostAsJsonAsync(
            Endpoint(workspace.Id),
            RequestBody());

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);

        Assert.True(await fixture.Db.Workspaces.AnyAsync(
            item => item.Id == workspace.Id));

        Assert.Empty(await fixture.Db.WorkspacePurgeAuditEvents
            .Where(item => item.WorkspaceId == workspace.Id)
            .ToListAsync());
    }

    [Fact]
    public async Task AuthenticatedNonAdministrator_IsForbidden()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("purge-owner-rejected");
        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await MarkPurgeEligibleAsync(
            fixture, workspace.Id, owner.Id);

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, owner.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            Endpoint(workspace.Id),
            csrf,
            RequestBody());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        Assert.True(await fixture.Db.Workspaces.AnyAsync(
            item => item.Id == workspace.Id));

        Assert.Empty(await fixture.Db.WorkspacePurgeAuditEvents
            .Where(item => item.WorkspaceId == workspace.Id)
            .ToListAsync());
    }

    [Fact]
    public async Task AuthenticatedAdministrator_WithoutCsrf_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("purge-csrf-owner");
        var administrator = await fixture.CreateUserAsync(
            "purge-csrf-administrator");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await MarkPurgeEligibleAsync(
            fixture, workspace.Id, owner.Id);

        await GrantAdministratorAsync(fixture, administrator);

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, administrator.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        using var response = await fixture.Client.PostAsJsonAsync(
            Endpoint(workspace.Id),
            RequestBody());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        Assert.True(await fixture.Db.Workspaces.AnyAsync(
            item => item.Id == workspace.Id));

        Assert.Empty(await fixture.Db.WorkspacePurgeAuditEvents
            .Where(item => item.WorkspaceId == workspace.Id)
            .ToListAsync());
    }

    [Fact]
    public async Task SystemAdministrator_CanPurgeEligibleWorkspace()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("purge-http-owner");
        var administrator = await fixture.CreateUserAsync(
            "purge-http-administrator");

        var workspace = await fixture.CreateWorkspaceAsync(owner);
        var originalName = workspace.Name;

        await MarkPurgeEligibleAsync(
            fixture, workspace.Id, owner.Id);

        await GrantAdministratorAsync(fixture, administrator);

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, administrator.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        csrf = await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            Endpoint(workspace.Id),
            csrf,
            RequestBody());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.False(await fixture.Db.Workspaces.AnyAsync(
            item => item.Id == workspace.Id));

        var audit = await fixture.Db.WorkspacePurgeAuditEvents
            .AsNoTracking()
            .SingleAsync(item => item.WorkspaceId == workspace.Id);

        Assert.Equal(originalName, audit.WorkspaceName);
        Assert.Equal(administrator.Id, audit.PurgedByUserId);
        Assert.Equal(owner.Id, audit.DeletionRequestedByUserId);
        Assert.Equal(
            "Approved permanent workspace removal",
            audit.Reason);
    }
}