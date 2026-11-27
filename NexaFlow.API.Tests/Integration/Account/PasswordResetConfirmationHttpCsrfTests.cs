using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetConfirmationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetConfirmationHttpCsrfTests
{
    [Fact]
    public async Task InvalidCsrfToken_PreservesAccountAndVerification()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-http-invalid-csrf");

        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        await fixture.GetCsrfAsync();

        using var response = await fixture.PostWithCsrfAsync(
            Endpoint,
            "invalid-csrf-token",
            CreateDto(request.Id, token));

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        Assert.Contains(
            "Invalid or missing CSRF token.",
            await response.Content.ReadAsStringAsync());

        var stored = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == request.Id);

        Assert.Null(stored.ConsumedAt);
        Assert.Null(stored.CancelledAt);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalHash, account.PasswordHash);
        Assert.Equal(originalStamp, account.SecurityStamp);

        Assert.False(await fixture.Db.AccountSecurityNotifications
            .AnyAsync(item => item.UserId == user.Id));

        using var retry = await ConfirmHttpAsync(
            fixture, request.Id, token);

        Assert.Equal(HttpStatusCode.OK, retry.StatusCode);
    }
}
