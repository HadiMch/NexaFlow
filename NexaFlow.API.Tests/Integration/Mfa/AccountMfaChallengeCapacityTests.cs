using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaChallengeCapacityTests
{
    [Fact]
    public async Task Issuance_EnforcesActiveChallengeCapacity()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "mfa-challenge-capacity");

        var session = await AccountMfaTestHelper.CreateSessionAsync(
            fixture, user);

        var enrollment = await AccountMfaTestHelper.EnableAsync(
            fixture, user, session);

        var challenges = new List<AccountMfaChallengeResult>();

        for (var index = 0; index < 5; index++)
        {
            challenges.Add(
                await AccountMfaTestHelper.IssueChallengeAsync(
                    fixture, user.Id));
        }

        Assert.Equal(
            5,
            challenges.Select(item => item.ChallengeToken)
                .Distinct()
                .Count());

        using (var scope = fixture.CreateIndependentScope())
        {
            var service = scope.ServiceProvider
                .GetRequiredService<AccountMfaChallengeIssuanceService>();

            var blocked = await service.IssueAsync(
                user.Id,
                AuthenticationTestFixture.Password,
                CancellationToken.None);

            Assert.Equal(
                AccountMfaOperationStatus.VerificationUnavailable,
                blocked.Status);

            Assert.Null(blocked.Value);
        }

        Assert.Equal(
            5,
            await fixture.Db.AccountMfaChallenges.CountAsync(
                item =>
                    item.UserId == user.Id &&
                    item.ConsumedAt == null &&
                    item.CancelledAt == null));

        var completed = await AccountMfaTestHelper.CompleteAsync(
            fixture,
            challenges[0].ChallengeToken,
            enrollment.RecoveryCodes[0]);

        Assert.Equal(
            AccountMfaOperationStatus.Success,
            completed.Status);

        var replacement = await AccountMfaTestHelper
            .IssueChallengeAsync(fixture, user.Id);

        Assert.NotNull(replacement);

        Assert.Equal(
            5,
            await fixture.Db.AccountMfaChallenges.CountAsync(
                item =>
                    item.UserId == user.Id &&
                    item.ConsumedAt == null &&
                    item.CancelledAt == null));
    }
}
