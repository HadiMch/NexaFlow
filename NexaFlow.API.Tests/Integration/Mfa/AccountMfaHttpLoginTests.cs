using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaHttpLoginTests
{
    [Fact]
    public async Task PasswordOnlyLogin_DoesNotAuthenticateMfaAccount()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("mfa-http-login");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var enrollment = await AccountMfaTestHelper.EnableAsync(
            fixture, user, session);

        var challenge = await AccountMfaHttpTestHelper.IssueAsync(
            fixture, user.Email!);

        Assert.Null(fixture.SelectedSessionId);

        using var before = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            before.StatusCode);

        Assert.False(await fixture.Db.AccountSessions.AnyAsync(
            item =>
                item.UserId == user.Id &&
                item.RevokedAt == null));

        await AccountMfaHttpTestHelper.CompleteAndSelectAsync(
            fixture,
            challenge.ChallengeToken,
            enrollment.RecoveryCodes[0]);

        using var after = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.OK,
            after.StatusCode);
    }

    [Fact]
    public async Task IncorrectRecoveryCode_DoesNotIssueAuthenticationCookie()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("mfa-http-invalid");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        await AccountMfaTestHelper.EnableAsync(
            fixture, user, session);

        var challenge = await AccountMfaHttpTestHelper.IssueAsync(
            fixture, user.Email!);

        using var response = await AccountMfaHttpTestHelper.CompleteAsync(
            fixture,
            challenge.ChallengeToken,
            "invalid-recovery-code");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);

        AccountMfaHttpTestHelper.AssertNoAuthenticationCookie(response);

        Assert.False(await fixture.Db.AccountSessions.AnyAsync(
            item =>
                item.UserId == user.Id &&
                item.RevokedAt == null));
    }

    [Fact]
    public async Task InvalidChallenge_DoesNotAuthenticate()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var challenge =
            new NexaFlow.API.Services.Mfa
                .AccountMfaChallengeTokenService().Generate();

        using var response = await AccountMfaHttpTestHelper.CompleteAsync(
            fixture,
            challenge,
            "invalid-recovery-code");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);

        AccountMfaHttpTestHelper.AssertNoAuthenticationCookie(response);
    }
}
