using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetTransactionIsolationTests
{
    [Fact]
    public async Task TokenCannotBeUsedWithAnotherRequestIdentifier()
    {
        await using var fixture = new AuthenticationTestFixture();

        var first = await fixture.CreateUserAsync(
            "reset-isolation-first");

        var second = await fixture.CreateUserAsync(
            "reset-isolation-second");

        var firstHash = first.PasswordHash;
        var secondHash = second.PasswordHash;

        var firstRequest =
            await CreatePersistedRequestAsync(fixture, first);

        var secondRequest =
            await CreatePersistedRequestAsync(fixture, second);

        var result = await ConfirmAsync(
            fixture,
            CreateDto(
                secondRequest.Request.Id,
                firstRequest.EncodedToken));

        Assert.Equal(
            PasswordResetConfirmationStatus.InvalidVerification,
            result.Status);

        Assert.Equal(
            firstHash,
            (await fixture.ReloadUserAsync(first.Id)).PasswordHash);

        Assert.Equal(
            secondHash,
            (await fixture.ReloadUserAsync(second.Id)).PasswordHash);

        var requests = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .Where(item =>
                item.Id == firstRequest.Request.Id ||
                item.Id == secondRequest.Request.Id)
            .ToListAsync();

        Assert.Equal(2, requests.Count);

        Assert.All(requests, item =>
        {
            Assert.Null(item.ConsumedAt);
            Assert.Null(item.CancelledAt);
        });
    }

    [Fact]
    public async Task SuccessfulReset_DoesNotModifyAnotherAccount()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "reset-isolation-owner");

        var other = await fixture.CreateUserAsync(
            "reset-isolation-other");

        var originalHash = other.PasswordHash;
        var originalStamp = other.SecurityStamp;

        var ownerRequest =
            await CreatePersistedRequestAsync(fixture, owner);

        var otherRequest =
            await CreatePersistedRequestAsync(fixture, other);

        Assert.True((await ConfirmAsync(
            fixture,
            CreateDto(
                ownerRequest.Request.Id,
                ownerRequest.EncodedToken))).Succeeded);

        var stored = await fixture.ReloadUserAsync(other.Id);

        Assert.Equal(originalHash, stored.PasswordHash);
        Assert.Equal(originalStamp, stored.SecurityStamp);

        var pending = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == otherRequest.Request.Id);

        Assert.Null(pending.ConsumedAt);
        Assert.Null(pending.CancelledAt);

        Assert.Equal(
            otherRequest.Request.ConcurrencyStamp,
            pending.ConcurrencyStamp);
    }
}
