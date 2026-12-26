using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaPersistenceBindingTests
{
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task Completion_CannotOverrideStoredPreference(
        bool originalPreference,
        bool completionPreference)
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("mfa-binding");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var enrollment = await AccountMfaTestHelper.EnableAsync(
            fixture, user, session);

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            user.Email!,
            rememberMe: originalPreference);

        Assert.Equal(HttpStatusCode.Accepted, login.StatusCode);

        using var body = JsonDocument.Parse(
            await login.Content.ReadAsStringAsync());

        var challengeToken = body.RootElement
            .GetProperty("challengeToken").GetString()!;

        var completionCsrf = await fixture.GetCsrfAsync();

        using var completed = await fixture.PostWithCsrfAsync(
            "/api/auth/mfa/complete",
            completionCsrf,
            new
            {
                ChallengeToken = challengeToken,
                Code = enrollment.RecoveryCodes[0],
                UseRecoveryCode = true,
                RememberMe = completionPreference
            });

        if (completed.StatusCode == HttpStatusCode.BadRequest)
        {
            Assert.False(await fixture.Db.AccountSessions.AnyAsync(
                item =>
                    item.UserId == user.Id &&
                    item.RevokedAt == null));

            return;
        }

        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);

        var authenticatedSession = await fixture.Db.AccountSessions
            .AsNoTracking()
            .SingleAsync(item =>
                item.UserId == user.Id &&
                item.RevokedAt == null);

        Assert.Equal(
            originalPreference,
            authenticatedSession.IsPersistent);
    }
}
