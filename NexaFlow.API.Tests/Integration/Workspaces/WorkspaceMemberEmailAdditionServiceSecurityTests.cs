using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceMemberEmailAdditionServiceSecurityTests
{
    [Theory]
    [InlineData("admin")]
    [InlineData("member")]
    [InlineData("outsider")]
    [InlineData("inactive-owner")]
    [InlineData("revoked-owner")]
    public async Task UnauthorizedActor_CannotInsertMembership(
        string scenario)
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync("email-service-owner");
        var actor = await fixture.CreateUserAsync("email-service-actor");
        var target = await fixture.CreateUserAsync("email-service-target");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        var actorId = actor.Id;

        switch (scenario)
        {
            case "admin":
                await AddMemberAsync(
                    fixture, workspace.Id, actor.Id, WorkspaceRole.Admin);
                break;

            case "member":
                await AddMemberAsync(
                    fixture, workspace.Id, actor.Id, WorkspaceRole.Member);
                break;

            case "inactive-owner":
                actorId = owner.Id;

                await fixture.Db.Users
                    .Where(u => u.Id == owner.Id)
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(u => u.IsActive, false));
                break;

            case "revoked-owner":
                actorId = owner.Id;

                await fixture.Db.WorkspaceMemberships
                    .Where(m =>
                        m.WorkspaceId == workspace.Id &&
                        m.UserId == owner.Id)
                    .ExecuteDeleteAsync();
                break;
        }

        fixture.Db.ChangeTracker.Clear();

        using var scope = fixture.CreateIndependentScope();

        var service = scope.ServiceProvider
            .GetRequiredService<WorkspaceMemberEmailAdditionService>();

        var result = await service.AddAsync(
            workspace.Id,
            actorId,
            fixture.Users.NormalizeEmail(target.Email!)!,
            CancellationToken.None);

        Assert.Null(result);

        Assert.False(
            await fixture.Db.WorkspaceMemberships
                .AsNoTracking()
                .AnyAsync(m =>
                    m.WorkspaceId == workspace.Id &&
                    m.UserId == target.Id));
    }
}
