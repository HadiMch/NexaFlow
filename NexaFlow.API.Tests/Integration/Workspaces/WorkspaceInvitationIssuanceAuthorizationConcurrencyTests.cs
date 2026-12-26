using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationIssuanceAuthorizationConcurrencyTests
{
    [Theory]
    [InlineData("deactivation")]
    [InlineData("demotion")]
    [InlineData("removal")]
    public async Task AuthorizationLostBeforeLock_PreventsIssuance(
        string scenario)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "issuance-authorization-race");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var connection =
            fixture.Db.Database.GetConnectionString()!;

        var independentOptions =
            new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql(connection)
                .Options;

        var interceptor =
            new WorkspaceInvitationOwnerLockInterceptor(async ct =>
            {
                await using var db =
                    new AppDbContext(independentOptions);

                int affected;

                if (scenario == "deactivation")
                {
                    affected = await db.Users
                        .Where(user => user.Id == owner.Id)
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(
                                user => user.IsActive, false),
                            ct);
                }
                else
                {
                    var memberships = db.WorkspaceMemberships
                        .Where(member =>
                            member.WorkspaceId == workspace.Id &&
                            member.UserId == owner.Id);

                    affected = scenario == "demotion"
                        ? await memberships.ExecuteUpdateAsync(
                            setters => setters.SetProperty(
                                member => member.Role,
                                WorkspaceRole.Admin),
                            ct)
                        : await memberships.ExecuteDeleteAsync(ct);
                }

                Assert.Equal(1, affected);
            });

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connection)
            .AddInterceptors(interceptor)
            .Options;

        await using var issuanceDb = new AppDbContext(options);

        var helper = new WorkspaceInvitationIssuanceTestHelper();

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var result = await helper.CreateService(issuanceDb)
            .IssueAsync(
                workspace.Id,
                owner.Id,
                "authorization-race@example.com",
                timeout.Token);

        Assert.Equal(1, interceptor.Invocations);

        Assert.True(result is
            WorkspaceInvitationIssuanceResult.Forbidden or
            WorkspaceInvitationIssuanceResult.Conflict);

        fixture.Db.ChangeTracker.Clear();

        Assert.False(await fixture.Db.WorkspaceInvitations
            .AnyAsync(item =>
                item.WorkspaceId == workspace.Id));

        Assert.False(await fixture.Db.WorkspaceInvitationDeliveries
            .AnyAsync(item =>
                item.Invitation.WorkspaceId == workspace.Id));
    }
}
