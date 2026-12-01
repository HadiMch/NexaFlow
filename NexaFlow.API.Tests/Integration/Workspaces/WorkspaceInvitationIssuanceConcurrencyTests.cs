using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationIssuanceConcurrencyTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ConcurrentIssuance_PreservesDatabaseInvariants(
        bool sameRecipient)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "invitation-concurrency");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var interceptor =
            new WorkspaceInvitationIssuanceConcurrencyInterceptor();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        await using var firstDb = new AppDbContext(options);
        await using var secondDb = new AppDbContext(options);

        var helper = new WorkspaceInvitationIssuanceTestHelper();

        var first = helper.CreateService(
            firstDb, maximumPending: sameRecipient ? 100 : 1);

        var second = helper.CreateService(
            secondDb, maximumPending: sameRecipient ? 100 : 1);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var firstTask = first.IssueAsync(
            workspace.Id,
            owner.Id,
            "first@example.com",
            timeout.Token);

        var secondTask = second.IssueAsync(
            workspace.Id,
            owner.Id,
            sameRecipient
                ? "FIRST@example.com"
                : "second@example.com",
            timeout.Token);

        try
        {
            await interceptor.WaitUntilReadyAsync(timeout.Token);
        }
        finally
        {
            interceptor.Release();

            await Task.WhenAll(firstTask, secondTask);
        }

        var results = await Task.WhenAll(firstTask, secondTask);

        Assert.Single(results, result =>
            result == WorkspaceInvitationIssuanceResult.Created);

        Assert.Single(results, result =>
            result is WorkspaceInvitationIssuanceResult.Conflict or
                WorkspaceInvitationIssuanceResult.Suppressed);

        fixture.Db.ChangeTracker.Clear();

        var invitations = await fixture.Db.WorkspaceInvitations
            .Where(item => item.WorkspaceId == workspace.Id)
            .ToListAsync();

        var invitation = Assert.Single(invitations);

        Assert.Null(invitation.RevokedAt);

        Assert.Equal(1, await fixture.Db.WorkspaceInvitationDeliveries
            .CountAsync(item => item.InvitationId == invitation.Id));
    }
}
