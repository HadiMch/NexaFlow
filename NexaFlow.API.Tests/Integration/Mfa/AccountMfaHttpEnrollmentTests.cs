using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Mfa;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaHttpEnrollmentTests
{
    [Fact]
    public async Task EnrollmentAndConfirmation_CompleteThroughHttp()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("mfa-http-enroll");

        var csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf, user.Email!);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        csrf = await fixture.GetCsrfAsync();

        using var enrollment = await fixture.PostWithCsrfAsync(
            "/api/account/mfa/enroll",
            csrf,
            new
            {
                Password = AuthenticationTestFixture.Password
            });

        Assert.Equal(HttpStatusCode.OK, enrollment.StatusCode);

        Assert.True(
            enrollment.Headers.CacheControl?.NoStore == true);

        var setup = await enrollment.Content
            .ReadFromJsonAsync<AccountMfaEnrollmentResult>();

        Assert.NotNull(setup);

        using var statusResponse = await fixture.Client.GetAsync(
            "/api/account/mfa/status");

        Assert.Equal(
            HttpStatusCode.OK,
            statusResponse.StatusCode);

        var status = await statusResponse.Content
            .ReadFromJsonAsync<AccountMfaStatusResponse>();

        Assert.NotNull(status);
        Assert.True(status.Available);
        Assert.True(status.EnrollmentPending);
        Assert.False(status.Enabled);

        csrf = await fixture.GetCsrfAsync();

        using var confirmation = await fixture.PostWithCsrfAsync(
            "/api/account/mfa/confirm",
            csrf,
            new
            {
                Code = AccountMfaTestHelper.GenerateTotp(setup.Key)
            });

        Assert.Equal(
            HttpStatusCode.OK,
            confirmation.StatusCode);

        Assert.True(
            confirmation.Headers.CacheControl?.NoStore == true);

        var result = await confirmation.Content
            .ReadFromJsonAsync<AccountMfaConfirmationResult>();

        Assert.NotNull(result);
        Assert.Equal(10, result.RecoveryCodes.Count);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.True(account.TwoFactorEnabled);

        Assert.False(await fixture.Db.AccountSessions.AnyAsync(
            item =>
                item.UserId == user.Id &&
                item.RevokedAt == null));

        using var me = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            me.StatusCode);
    }
}
