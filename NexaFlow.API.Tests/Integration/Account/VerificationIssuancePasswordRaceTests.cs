using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Data;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class VerificationIssuancePasswordRaceTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PasswordChange_RejectsConcurrentObsoleteIssuance(
        bool passwordReset)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "verification-issuance-password-race");

        var expectedStamp = user.SecurityStamp!;

        var emailRequest =
            EmailChangeIssuanceTestHelper.CreateRequest(user);

        var resetRequest =
            PasswordResetPersistenceTestHelper.CreateRequest(user);

        using var issuanceScope =
            fixture.CreateIndependentScope();

        var db = issuanceScope.ServiceProvider
            .GetRequiredService<AppDbContext>();

        using var timeout =
            new CancellationTokenSource(TimeSpan.FromSeconds(30));

        var interceptor = fixture.VerificationIssuanceConcurrency;
        var gate = interceptor.Arm();

        var issuance = passwordReset
            ? issuanceScope.ServiceProvider
                .GetRequiredService<PendingPasswordResetStore>()
                .TryCreateForAccountAsync(
                    resetRequest,
                    expectedStamp,
                    TimeSpan.FromMinutes(1),
                    timeout.Token)
            : issuanceScope.ServiceProvider
                .GetRequiredService<PendingEmailChangeStore>()
                .ReplaceForAccountAsync(
                    emailRequest,
                    expectedStamp,
                    timeout.Token);

        try
        {
            await gate.WaitUntilReadyAsync(timeout.Token);

            Assert.False(issuance.IsCompleted);

            var changed =
                await AccountPasswordTransactionTestHelper
                    .CreateService(fixture)
                    .ChangePasswordAsync(
                        user,
                        AccountPasswordTransactionTestHelper
                            .CreateRequest(),
                        timeout.Token);

            Assert.True(changed.Succeeded);
        }
        finally
        {
            interceptor.Disarm();

            await issuance;
        }

        Assert.False(await issuance);

        Assert.False(await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .AnyAsync(item => item.UserId == user.Id));

        Assert.False(await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .AnyAsync(item => item.UserId == user.Id));

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.NotEqual(expectedStamp, account.SecurityStamp);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            account,
            AccountPasswordTransactionTestHelper.NewPassword));

        Assert.Null(db.Database.CurrentTransaction);
        Assert.Empty(db.ChangeTracker.Entries());
        Assert.Empty(fixture.EmailSender.Messages);
    }
}
