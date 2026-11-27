using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetTransactionTestHelper;

using static NexaFlow.API.Tests.Integration.Account
    .PasswordResetConfirmationHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class PasswordResetConfirmationHttpSessionTests
{
    [Fact]
    public async Task SuccessfulReset_RevokesAuthenticatedOwnerSession()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-http-owner-session");

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, user);

        await AccountEmailChangeHttpTestHelper.LoginAsync(
            fixture, user.Email!);

        using var before = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, before.StatusCode);

        using var response = await ConfirmHttpAsync(
            fixture, request.Id, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var after = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    [Fact]
    public async Task SuccessfulReset_PreservesUnrelatedAccountSession()
    {
        await using var fixture = new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "reset-http-recovery-owner");

        var other = await fixture.CreateUserAsync(
            "reset-http-unrelated-session");

        var otherHash = other.PasswordHash;
        var otherStamp = other.SecurityStamp;

        var (request, token) =
            await CreatePersistedRequestAsync(fixture, owner);

        await AccountEmailChangeHttpTestHelper.LoginAsync(
            fixture, other.Email!);

        using var response = await ConfirmHttpAsync(
            fixture, request.Id, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var me = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);

        var account = await fixture.ReloadUserAsync(other.Id);

        Assert.Equal(otherHash, account.PasswordHash);
        Assert.Equal(otherStamp, account.SecurityStamp);

        Assert.False(await fixture.Db.AccountSecurityNotifications
            .AnyAsync(item => item.UserId == other.Id));

        var recovered = await fixture.ReloadUserAsync(owner.Id);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            recovered, NewPassword));
    }

    [Fact]
    public async Task FailedReset_PreservesAuthenticatedOwnerSession()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "reset-http-failed-session");

        var (request, _) =
            await CreatePersistedRequestAsync(fixture, user);

        await AccountEmailChangeHttpTestHelper.LoginAsync(
            fixture, user.Email!);

        using var rejected = await ConfirmHttpAsync(
            fixture, request.Id, "invalid-token");

        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);

        using var me = await fixture.Client.GetAsync(
            "/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }
}
