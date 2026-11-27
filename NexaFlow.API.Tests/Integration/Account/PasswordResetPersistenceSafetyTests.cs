using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetPersistenceTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetPersistenceSafetyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PendingChanges_AreRejected(
        bool protectedPersistence)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-persistence-owner");

        var other = await fixture.CreateUserAsync(
            "reset-persistence-other");

        var originalName = other.FirstName;

        other.FirstName = "Uncommitted modification";

        var request = CreateRequest(user);

        var store = new PendingPasswordResetStore(
            fixture.Db, TimeProvider.System);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => protectedPersistence
                ? store.TryCreateForAccountAsync(
                    request,
                    user.SecurityStamp!,
                    TimeSpan.FromMinutes(1))
                : store.ReplaceAsync(request));

        Assert.True(fixture.Db.ChangeTracker.HasChanges());

        var stored = await fixture.ReloadUserAsync(other.Id);

        Assert.Equal(originalName, stored.FirstName);

        Assert.False(await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .AnyAsync(item => item.UserId == user.Id));

        Assert.Null(fixture.Db.Database.CurrentTransaction);
        Assert.Empty(fixture.EmailSender.Messages);
    }
}
