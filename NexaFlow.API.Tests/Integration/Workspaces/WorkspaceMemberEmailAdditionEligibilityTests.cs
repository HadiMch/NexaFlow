using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberAdditionTestHelper;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberEmailAdditionTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceMemberEmailAdditionEligibilityTests
{
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public async Task IneligibleAccount_IsRejected(
        bool active,
        bool confirmed)
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("email-eligible-owner");
        var target = await fixture.CreateUserAsync("email-eligible-target");

        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        await fixture.Db.Users
            .Where(u => u.Id == target.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(u => u.IsActive, active)
                .SetProperty(u => u.EmailConfirmed, confirmed));

        fixture.Db.ChangeTracker.Clear();

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await PostEmailAsync(
            fixture, workspace.Id, target.Email!, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        Assert.Null(
            await GetRoleAsync(fixture, workspace.Id, target.Id));
    }

    [Fact]
    public async Task UnknownEmail_IsRejected()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("email-unknown-owner");

        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await PostEmailAsync(
            fixture,
            workspace.Id,
            $"{Guid.NewGuid():N}@example.com",
            csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Owner_CannotAddSelf()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("email-self-owner");

        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await PostEmailAsync(
            fixture, workspace.Id, owner.Email!, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        Assert.Equal(
            WorkspaceRole.Owner,
            await GetRoleAsync(fixture, workspace.Id, owner.Id));
    }

    [Fact]
    public async Task ExistingMembership_IsNotModified()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("email-existing-owner");
        var target = await fixture.CreateUserAsync("email-existing-target");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);
        await AddMemberAsync(
            fixture, workspace.Id, target.Id, WorkspaceRole.Admin);

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var response = await PostEmailAsync(
            fixture, workspace.Id, target.Email!, csrf);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        Assert.Equal(
            WorkspaceRole.Admin,
            await GetRoleAsync(fixture, workspace.Id, target.Id));
    }
}
