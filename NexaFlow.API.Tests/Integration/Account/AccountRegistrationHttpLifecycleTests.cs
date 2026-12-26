using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Models;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationHttpLifecycleTests
{
    [Fact]
    public async Task RegistrationRequiresVerificationBeforeSignIn()
    {
        await using var test =
            new AccountRegistrationHttpTestHelper();

        var fixture = test.Fixture;

        var confirmation =
            await test.SubmitAndCreateConfirmationAsync();

        var csrf = await fixture.GetCsrfAsync();

        using var rejected = await fixture.LoginAsync(
            csrf,
            test.Email,
            AccountRegistrationHttpTestHelper.Password);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            rejected.StatusCode);

        var user = await fixture.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Email == test.Email);

        Assert.False(user.EmailConfirmed);

        Assert.False(await fixture.Db.AccountSessions
            .AnyAsync(item => item.UserId == user.Id));

        csrf = await fixture.GetCsrfAsync();

        using var verified = await fixture.PostWithCsrfAsync(
            AccountRegistrationHttpTestHelper.ConfirmEndpoint,
            csrf,
            confirmation);

        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);

        csrf = await fixture.GetCsrfAsync();

        using var login = await fixture.LoginAsync(
            csrf,
            test.Email,
            AccountRegistrationHttpTestHelper.Password);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        Assert.False(
            string.IsNullOrWhiteSpace(
                fixture.SelectedSessionId));

        using var me =
            await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);

        var membership =
            await fixture.Db.WorkspaceMemberships
                .AsNoTracking()
                .SingleAsync(item =>
                    item.UserId == user.Id);

        Assert.Equal(WorkspaceRole.Owner, membership.Role);

        Assert.Single(
            await fixture.Db.AccountSessions
                .Where(item =>
                    item.UserId == user.Id &&
                    item.RevokedAt == null)
                .ToListAsync());

        csrf = await fixture.GetCsrfAsync();

        using var logout = await fixture.PostWithCsrfAsync(
            "/api/auth/logout",
            csrf);

        Assert.Equal(
            HttpStatusCode.NoContent,
            logout.StatusCode);

        Assert.False(await fixture.Db.AccountSessions
            .AnyAsync(item =>
                item.UserId == user.Id &&
                item.RevokedAt == null));
    }
}
