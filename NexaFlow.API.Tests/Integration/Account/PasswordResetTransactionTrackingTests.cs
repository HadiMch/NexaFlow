using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetTransactionTrackingTests
{
    [Fact]
    public async Task UnrelatedPendingChanges_AreNotCommitted()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "reset-tracking-owner");

        var other = await fixture.CreateUserAsync(
            "reset-tracking-other");

        var originalName = other.FirstName;

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, owner);

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var service = scope.ServiceProvider
            .GetRequiredService<PasswordResetConfirmationService>();

        var tracked = await db.Users.SingleAsync(
            item => item.Id == other.Id);

        tracked.FirstName = "Unrelated modification";

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.ConfirmAsync(
                CreateDto(request.Id, token)));

        Assert.True(db.ChangeTracker.HasChanges());

        var stored = await fixture.ReloadUserAsync(other.Id);

        Assert.Equal(originalName, stored.FirstName);

        var pending = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Null(pending.ConsumedAt);
    }

    [Fact]
    public async Task StaleTrackedAccount_IsReloadedBeforeVerification()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-stale-tracking");

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        using var scope = fixture.CreateIndependentScope();

        var db = scope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        var service = scope.ServiceProvider
            .GetRequiredService<PasswordResetConfirmationService>();

        var tracked = await db.Users.SingleAsync(
            item => item.Id == user.Id);

        Assert.True(tracked.IsActive);

        user.IsActive = false;

        var update = await fixture.Users.UpdateAsync(user);

        Assert.True(update.Succeeded);
        Assert.True(tracked.IsActive);

        var result = await service.ConfirmAsync(
            CreateDto(request.Id, token));

        Assert.Equal(
            PasswordResetConfirmationStatus.InvalidVerification,
            result.Status);

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Null(stored.ConsumedAt);
    }
}
