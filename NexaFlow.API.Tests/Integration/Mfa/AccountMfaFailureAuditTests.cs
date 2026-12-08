using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaFailureAuditTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RejectedAuthentication_RecordsSecurityActivity(
        bool invalidPassword)
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("mfa-failure-audit");

        var session = await AccountMfaTestHelper.CreateSessionAsync(
            fixture, user);

        await AccountMfaTestHelper.EnableAsync(
            fixture, user, session);

        if (invalidPassword)
        {
            using var scope = fixture.CreateIndependentScope();

            var service = scope.ServiceProvider
                .GetRequiredService<AccountMfaChallengeIssuanceService>();

            var result = await service.IssueAsync(
                user.Id,
                "incorrect-password",
                CancellationToken.None);

            Assert.Equal(
                AccountMfaOperationStatus.InvalidPassword,
                result.Status);
        }
        else
        {
            var challenge = await AccountMfaTestHelper
                .IssueChallengeAsync(fixture, user.Id);

            var result = await AccountMfaTestHelper.CompleteAsync(
                fixture,
                challenge.ChallengeToken,
                "invalid-recovery-code");

            Assert.Equal(
                AccountMfaOperationStatus.InvalidCode,
                result.Status);
        }

        Assert.Equal(
            1,
            await fixture.Db.AccountSecurityEvents.CountAsync(
                item =>
                    item.UserId == user.Id &&
                    item.Type == AccountSecurityEventType.SignInFailed));

        Assert.False(await fixture.Db.AccountSessions.AnyAsync(
            item =>
                item.UserId == user.Id &&
                item.RevokedAt == null));
    }
}
