using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeRequestDeliveryTests
{
    [Fact]
    public async Task DeliveryFailure_CancelsPendingRequest()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-delivery-failed");

        fixture.EmailSender.FailDelivery = true;

        var result = await fixture.EmailChangeRequests
            .RequestAsync(user, CreateRequest());

        Assert.Equal(
            EmailChangeRequestStatus.DeliveryFailed,
            result.Status);

        Assert.False(result.Succeeded);
        Assert.Null(result.ExpiresAt);

        var pending = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.NotNull(pending.CancelledAt);
        Assert.Null(pending.ConsumedAt);

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task DeliveryFailure_PreservesOriginalAccountEmail()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-delivery-identity");

        var originalEmail = user.Email;
        var originalUserName = user.UserName;
        var originalSecurityStamp = user.SecurityStamp;

        fixture.EmailSender.FailDelivery = true;

        var result = await fixture.EmailChangeRequests
            .RequestAsync(user, CreateRequest());

        Assert.Equal(
            EmailChangeRequestStatus.DeliveryFailed,
            result.Status);

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalEmail, stored.Email);
        Assert.Equal(originalUserName, stored.UserName);
        Assert.Equal(originalSecurityStamp, stored.SecurityStamp);
        Assert.True(stored.EmailConfirmed);
    }

    [Fact]
    public async Task DeliveryCancellation_CancelsPendingRequest()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-delivery-cancel");

        fixture.EmailSender.CancelDelivery = true;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => fixture.EmailChangeRequests.RequestAsync(
                user,
                CreateRequest()));

        var pending = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.NotNull(pending.CancelledAt);
        Assert.Null(pending.ConsumedAt);

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task FailedReplacement_LeavesNoActiveRequest()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-delivery-replace");

        var firstResult = await fixture.EmailChangeRequests
            .RequestAsync(user, CreateRequest());

        Assert.True(firstResult.Succeeded);

        fixture.EmailSender.FailDelivery = true;

        var secondResult = await fixture.EmailChangeRequests
            .RequestAsync(user, CreateRequest());

        Assert.Equal(
            EmailChangeRequestStatus.DeliveryFailed,
            secondResult.Status);

        var requests = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .ToListAsync();

        Assert.Equal(2, requests.Count);

        Assert.All(requests, item =>
        {
            Assert.NotNull(item.CancelledAt);
            Assert.Null(item.ConsumedAt);
        });

        Assert.Single(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task DeliveryFailure_AllowsSuccessfulRetry()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-delivery-retry");

        fixture.EmailSender.FailDelivery = true;

        var failedResult = await fixture.EmailChangeRequests
            .RequestAsync(user, CreateRequest());

        Assert.Equal(
            EmailChangeRequestStatus.DeliveryFailed,
            failedResult.Status);

        fixture.EmailSender.FailDelivery = false;

        user = await fixture.ReloadUserAsync(user.Id);

        var successfulResult = await fixture.EmailChangeRequests
            .RequestAsync(user, CreateRequest());

        Assert.True(successfulResult.Succeeded);

        var requests = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .ToListAsync();

        Assert.Equal(2, requests.Count);

        Assert.Single(requests, item =>
            item.CancelledAt != null);

        Assert.Single(requests, item =>
            item.CancelledAt == null &&
            item.ConsumedAt == null);

        Assert.Single(fixture.EmailSender.Messages);
    }

    private static RequestEmailChangeDto CreateRequest()
    {
        return new RequestEmailChangeDto
        {
            NewEmail =
                $"replacement-{Guid.NewGuid():N}@example.com",

            CurrentPassword =
                AuthenticationTestFixture.Password
        };
    }
}