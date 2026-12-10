using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaPasswordRecoveryTests
{
    [Fact]
    public async Task PasswordReset_PreservesEnrolledMfaAndRecoveryCodes()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "mfa-password-recovery");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var enrollment = await AccountMfaTestHelper
            .EnableAsync(fixture, user, session);

        var account = await fixture.ReloadUserAsync(user.Id);

        var originalStamp = account.SecurityStamp;

        var originalHashes = await fixture.Db.AccountMfaRecoveryCodes
            .AsNoTracking()
            .Where(item => item.UserId == user.Id)
            .OrderBy(item => item.CodeHash)
            .Select(item => item.CodeHash)
            .ToArrayAsync();

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, account);

        var result = await ConfirmAsync(
            fixture, CreateDto(request.Id, token));

        Assert.True(result.Succeeded);

        account = await fixture.ReloadUserAsync(user.Id);

        Assert.True(account.TwoFactorEnabled);
        Assert.True(account.IsActive);
        Assert.True(account.EmailConfirmed);
        Assert.NotEqual(originalStamp, account.SecurityStamp);

        Assert.True(await fixture.Db.AccountMfaAuthenticators
            .AnyAsync(item =>
                item.UserId == user.Id &&
                item.EnabledAt != null));

        var currentHashes = await fixture.Db.AccountMfaRecoveryCodes
            .AsNoTracking()
            .Where(item =>
                item.UserId == user.Id &&
                item.ConsumedAt == null)
            .OrderBy(item => item.CodeHash)
            .Select(item => item.CodeHash)
            .ToArrayAsync();

        Assert.Equal(10, currentHashes.Length);
        Assert.Equal(originalHashes, currentHashes);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            account, NewPassword));

        Assert.False(await fixture.Users.CheckPasswordAsync(
            account, AuthenticationTestFixture.Password));

        using var scope = fixture.CreateIndependentScope();

        var challenge = await scope.ServiceProvider
            .GetRequiredService<AccountMfaChallengeIssuanceService>()
            .IssueAsync(
                user.Id,
                NewPassword,
                CancellationToken.None);

        Assert.Equal(
            AccountMfaOperationStatus.Success,
            challenge.Status);

        Assert.NotNull(challenge.Value);

        Assert.False(await fixture.Db.AccountSessions.AnyAsync(
            item =>
                item.UserId == user.Id &&
                item.RevokedAt == null));

        var login = await AccountMfaTestHelper.CompleteAsync(
            fixture,
            challenge.Value.ChallengeToken,
            enrollment.RecoveryCodes[0]);

        Assert.Equal(
            AccountMfaOperationStatus.Success,
            login.Status);
    }

    [Fact]
    public async Task PasswordReset_InvalidatesExistingMfaChallenge()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync(
            "mfa-reset-challenge");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var enrollment = await AccountMfaTestHelper
            .EnableAsync(fixture, user, session);

        var challenge = await AccountMfaTestHelper
            .IssueChallengeAsync(fixture, user.Id);

        var account = await fixture.ReloadUserAsync(user.Id);

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, account);

        Assert.True((await ConfirmAsync(
            fixture,
            CreateDto(request.Id, token))).Succeeded);

        var login = await AccountMfaTestHelper.CompleteAsync(
            fixture,
            challenge.ChallengeToken,
            enrollment.RecoveryCodes[0]);

        Assert.Equal(
            AccountMfaOperationStatus.InvalidChallenge,
            login.Status);

        Assert.Null(login.Value);

        Assert.Equal(10,
            await fixture.Db.AccountMfaRecoveryCodes.CountAsync(
                item =>
                    item.UserId == user.Id &&
                    item.ConsumedAt == null));

        Assert.False(await fixture.Db.AccountSessions.AnyAsync(
            item =>
                item.UserId == user.Id &&
                item.RevokedAt == null));
    }
}
