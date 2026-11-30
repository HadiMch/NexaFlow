using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Security;
using static NexaFlow.API.Tests.Integration.Workspaces.WorkspaceMemberRoleTestHelper;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceMemberEmailAdditionConcurrencyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ConcurrentAddition_CreatesOnlyOneMembership(
        bool mixAdditionMethods)
    {
        await using var fixture = new AuthenticationTestFixture();
        await fixture.AssertDatabaseReadyAsync();

        var owner = await fixture.CreateUserAsync("email-race-owner");
        var target = await fixture.CreateUserAsync("email-race-target");

        var workspace = await fixture.CreateWorkspaceAsync(owner);
        await SetOwnerAsync(fixture, workspace.Id, owner.Id);

        using var firstScope = fixture.CreateIndependentScope();
        using var secondScope = fixture.CreateIndependentScope();

        var firstService = firstScope.ServiceProvider
            .GetRequiredService<WorkspaceMemberEmailAdditionService>();

        var secondService = secondScope.ServiceProvider
            .GetRequiredService<WorkspaceMemberEmailAdditionService>();

        var idService = secondScope.ServiceProvider
            .GetRequiredService<WorkspaceMemberAdditionService>();

        var normalizedEmail =
            fixture.Users.NormalizeEmail(target.Email!)!;

        using var timeout = new CancellationTokenSource(
            TimeSpan.FromSeconds(30));

        var start = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<bool> FirstAsync()
        {
            await start.Task.WaitAsync(timeout.Token);

            return await firstService.AddAsync(
                workspace.Id,
                owner.Id,
                normalizedEmail,
                timeout.Token) is not null;
        }

        async Task<bool> SecondAsync()
        {
            await start.Task.WaitAsync(timeout.Token);

            if (mixAdditionMethods)
            {
                return await idService.AddAsync(
                    workspace.Id,
                    owner.Id,
                    target.Id,
                    timeout.Token) is not null;
            }

            return await secondService.AddAsync(
                workspace.Id,
                owner.Id,
                normalizedEmail,
                timeout.Token) is not null;
        }

        var first = FirstAsync();
        var second = SecondAsync();

        start.SetResult();

        var results = await Task.WhenAll(first, second);

        Assert.Single(results.Where(result => result));

        fixture.Db.ChangeTracker.Clear();

        var memberships = await fixture.Db.WorkspaceMemberships
            .AsNoTracking()
            .Where(m =>
                m.WorkspaceId == workspace.Id &&
                m.UserId == target.Id)
            .ToListAsync();

        var membership = Assert.Single(memberships);

        Assert.Equal(WorkspaceRole.Member, membership.Role);
    }
}
