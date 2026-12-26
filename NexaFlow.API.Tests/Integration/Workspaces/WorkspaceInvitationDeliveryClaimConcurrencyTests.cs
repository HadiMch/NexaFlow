using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Data;
using NexaFlow.API.Models;
using NexaFlow.API.Tests.Integration.Infrastructure;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Workspaces;

[Collection("Workspace invitation delivery queue")]
public sealed class WorkspaceInvitationDeliveryClaimConcurrencyTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task ConcurrentWorkers_CannotClaimSameDelivery(
        int deliveryCount)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "delivery-concurrency");

        var workspace = await fixture.CreateWorkspaceAsync(owner);

        await WorkspaceMemberRoleTestHelper.SetOwnerAsync(
            fixture, workspace.Id, owner.Id);

        var helper =
            new WorkspaceInvitationDeliveryQueueTestHelper();

        var ids = new List<Guid>();

        for (var index = 0; index < deliveryCount; index++)
        {
            var delivery = helper.AddDelivery(
                fixture.Db, workspace.Id, owner.Id);

            ids.Add(delivery.Id);
        }

        await fixture.Db.SaveChangesAsync();

        var interceptor =
            new WorkspaceInvitationDeliveryClaimInterceptor();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(fixture.Db.Database.GetConnectionString()!)
            .AddInterceptors(interceptor)
            .Options;

        await using var firstDb = new AppDbContext(options);
        await using var secondDb = new AppDbContext(options);

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var firstTask = helper.CreateClaims(firstDb)
            .ClaimNextAsync(timeout.Token);

        var secondTask = helper.CreateClaims(secondDb)
            .ClaimNextAsync(timeout.Token);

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

        var claims = results
            .OfType<NexaFlow.API.Services.Workspaces
                .WorkspaceInvitationDeliveryClaim>()
            .ToList();

        Assert.Equal(deliveryCount, claims.Count);

        Assert.Equal(
            deliveryCount,
            claims.Select(item => item.DeliveryId)
                .Distinct().Count());

        Assert.Equal(
            deliveryCount,
            claims.Select(item => item.LeaseId)
                .Distinct().Count());

        fixture.Db.ChangeTracker.Clear();

        var stored = await fixture.Db.WorkspaceInvitationDeliveries
            .Where(item => ids.Contains(item.Id))
            .ToListAsync();

        Assert.Equal(deliveryCount, stored.Count);

        foreach (var delivery in stored)
        {
            Assert.Equal(
                WorkspaceInvitationDeliveryStatus.Processing,
                delivery.Status);

            Assert.Equal(1, delivery.AttemptCount);

            var claim = Assert.Single(claims,
                item => item.DeliveryId == delivery.Id);

            Assert.Equal(claim.LeaseId, delivery.LeaseId);
        }
    }
}
