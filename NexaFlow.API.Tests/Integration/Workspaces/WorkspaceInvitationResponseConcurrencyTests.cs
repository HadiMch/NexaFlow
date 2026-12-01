using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationResponseConcurrencyTests
{
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public async Task ConcurrentResponses_ConsumeInvitationOnlyOnce(
        bool firstAccept,
        bool secondAccept)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "response-concurrency-owner");

        var recipient = await fixture.CreateUserAsync(
            "response-concurrency-recipient");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var helper = new WorkspaceInvitationResponseTestHelper();

        var (invitation, delivery, token) = helper.AddInvitation(
            fixture.Db,
            workspace.Id,
            owner.Id,
            recipient.Email!);

        await fixture.Db.SaveChangesAsync();

        var interceptor =
            new WorkspaceInvitationResponseConcurrencyInterceptor();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        await using var firstDb = new AppDbContext(options);
        await using var secondDb = new AppDbContext(options);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var first = helper.CreateService(firstDb).RespondAsync(
            invitation.Id, recipient.Id, token,
            firstAccept, timeout.Token);

        var second = helper.CreateService(secondDb).RespondAsync(
            invitation.Id, recipient.Id, token,
            secondAccept, timeout.Token);

        try
        {
            await interceptor.WaitUntilReadyAsync(timeout.Token);
        }
        finally
        {
            interceptor.Release();

            await Task.WhenAll(first, second);
        }

        var results = await Task.WhenAll(first, second);

        var winner = Assert.Single(results, result =>
            result is WorkspaceInvitationResponseResult.Accepted
                or WorkspaceInvitationResponseResult.Declined);

        var loser = Assert.Single(results, result =>
            result is not WorkspaceInvitationResponseResult.Accepted
                and not WorkspaceInvitationResponseResult.Declined);

        Assert.True(loser is
            WorkspaceInvitationResponseResult.Conflict or
            WorkspaceInvitationResponseResult.InvalidInvitation);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitations
            .AsNoTracking()
            .SingleAsync(item => item.Id == invitation.Id);

        var accepted =
            winner == WorkspaceInvitationResponseResult.Accepted;

        Assert.Equal(accepted, stored.AcceptedAt.HasValue);
        Assert.Equal(!accepted, stored.DeclinedAt.HasValue);
        Assert.Equal(
            accepted ? recipient.Id : null,
            stored.AcceptedByUserId);

        Assert.Equal(
            accepted ? 1 : 0,
            await fixture.Db.WorkspaceMemberships
                .CountAsync(item =>
                    item.WorkspaceId == workspace.Id &&
                    item.UserId == recipient.Id));

        var storedDelivery = await fixture.Db
            .WorkspaceInvitationDeliveries
            .AsNoTracking()
            .SingleAsync(item => item.Id == delivery.Id);

        Assert.Equal(
            WorkspaceInvitationDeliveryStatus.Cancelled,
            storedDelivery.Status);

        Assert.Null(storedDelivery.ProtectedToken);
        Assert.Null(storedDelivery.LeaseId);
    }
}
