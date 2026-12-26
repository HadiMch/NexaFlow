using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Workspaces;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

public sealed class WorkspaceInvitationRevocationConcurrencyTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ResponseAndRevocation_CannotBothSucceed(
        bool accept)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "revoke-race-owner");

        var recipient = await fixture.CreateUserAsync(
            "revoke-race-recipient");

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

        await using var responseDb = new AppDbContext(options);
        await using var revokeDb = new AppDbContext(options);

        var responseService = helper.CreateService(responseDb);

        var revocationService =
            new WorkspaceInvitationRevocationService(
                revokeDb,
                new WorkspaceInvitationOwnerLockService(revokeDb),
                new WorkspaceInvitationDeliveryCancellationService(
                    revokeDb),
                helper.Clock.Clock);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var responseTask = responseService.RespondAsync(
            invitation.Id, recipient.Id, token,
            accept, timeout.Token);

        var revocationTask = revocationService.RevokeAsync(
            workspace.Id, invitation.Id, owner.Id,
            timeout.Token);

        try
        {
            await interceptor.WaitUntilReadyAsync(timeout.Token);
        }
        finally
        {
            interceptor.Release();

            await Task.WhenAll(
                responseTask, revocationTask);
        }

        var response = await responseTask;
        var revocation = await revocationTask;

        var responseSucceeded = response ==
            (accept
                ? WorkspaceInvitationResponseResult.Accepted
                : WorkspaceInvitationResponseResult.Declined);

        var revoked = revocation ==
            WorkspaceInvitationRevocationResult.Revoked;

        Assert.NotEqual(responseSucceeded, revoked);

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitations
            .AsNoTracking()
            .SingleAsync(item => item.Id == invitation.Id);

        Assert.Equal(revoked, stored.RevokedAt.HasValue);

        Assert.Equal(
            responseSucceeded && accept,
            stored.AcceptedAt.HasValue);

        Assert.Equal(
            responseSucceeded && !accept,
            stored.DeclinedAt.HasValue);

        Assert.Equal(
            responseSucceeded && accept ? 1 : 0,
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
