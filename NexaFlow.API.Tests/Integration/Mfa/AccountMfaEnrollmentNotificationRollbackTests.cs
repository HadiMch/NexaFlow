using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaEnrollmentNotificationRollbackTests
{
    [Fact]
    public async Task NotificationFailure_RollsBackMfaActivation()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "mfa-notification-enroll-rollback");

        var originalStamp = user.SecurityStamp;

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var enrollment = await AccountMfaTestHelper.BeginAsync(
            fixture, user, session.Id);

        fixture.NotificationFailure.Arm(user.Id);

        try
        {
            using var scope = fixture.CreateIndependentScope();

            var service = scope.ServiceProvider
                .GetRequiredService<
                    AccountMfaEnrollmentConfirmationService>();

            await Assert.ThrowsAsync<DbUpdateException>(
                () => service.ConfirmAsync(
                    user.Id,
                    session.Id,
                    originalStamp!,
                    AccountMfaTestHelper.GenerateTotp(enrollment.Key),
                    CancellationToken.None));
        }
        finally
        {
            fixture.NotificationFailure.Disarm();
        }

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.False(account.TwoFactorEnabled);
        Assert.Equal(originalStamp, account.SecurityStamp);

        var authenticator =
            await fixture.Db.AccountMfaAuthenticators
                .AsNoTracking()
                .SingleAsync(item => item.UserId == user.Id);

        Assert.Null(authenticator.EnabledAt);
        Assert.Null(authenticator.LastAcceptedTimeStep);

        Assert.False(await fixture.Db.AccountMfaRecoveryCodes
            .AnyAsync(item => item.UserId == user.Id));

        var existingSession =
            await fixture.Db.AccountSessions
                .AsNoTracking()
                .SingleAsync(item => item.Id == session.Id);

        Assert.Null(existingSession.RevokedAt);

        Assert.False(await fixture.Db.AccountSecurityEvents
            .AnyAsync(item =>
                item.UserId == user.Id &&
                item.Type == AccountSecurityEventType.MfaEnabled));

        Assert.False(await fixture.Db.AccountSecurityNotifications
            .AnyAsync(item =>
                item.UserId == user.Id &&
                item.Type ==
                    AccountSecurityNotificationType.MfaEnabled));
    }
}
