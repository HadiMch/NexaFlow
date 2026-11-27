using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetConfirmationHttpSecurityTests
{
    private const string Endpoint =
        "/api/account/password-reset/confirm";

    [Fact]
    public async Task MissingCsrf_DoesNotConsumeVerification()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-confirm-http-csrf");

        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        using var response = await fixture.Client.PostAsJsonAsync(
            Endpoint,
            CreateDto(request.Id, token));

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains(
            "Invalid or missing CSRF token.",
            body);

        Assert.True(response.Headers.CacheControl?.NoStore == true);

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        Assert.Equal(
            request.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalHash, account.PasswordHash);
        Assert.Equal(originalStamp, account.SecurityStamp);

        Assert.False(await fixture.Db.AccountSecurityNotifications
            .AnyAsync(item => item.UserId == user.Id));

        Assert.Empty(fixture.EmailSender.Messages);
    }

    [Fact]
    public async Task AnonymousGetRequest_IsUnauthorized()
    {
        await using var fixture = new AuthenticationTestFixture();

        using var response = await fixture.Client.GetAsync(Endpoint);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task AuthenticatedGetRequest_CannotConfirmPasswordReset()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-confirm-http-get");

        await AccountEmailChangeHttpTestHelper.LoginAsync(
            fixture, user.Email!);

        using var response = await fixture.Client.GetAsync(Endpoint);

        Assert.Equal(
            HttpStatusCode.MethodNotAllowed,
            response.StatusCode);

        Assert.Empty(fixture.EmailSender.Messages);
    }
}
