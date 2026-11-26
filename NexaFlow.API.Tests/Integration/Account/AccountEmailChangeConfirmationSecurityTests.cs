using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .AccountEmailChangeHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountEmailChangeConfirmationSecurityTests
{
    [Fact]
    public async Task AnotherAccount_CannotConfirmStolenVerification()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var owner = await fixture.CreateUserAsync(
            "email-http-owner");

        var attacker = await fixture.CreateUserAsync(
            "email-http-other");

        var ownerEmail = owner.Email;
        var attackerEmail = attacker.Email;

        var csrf = await LoginAsync(fixture, owner.Email!);

        using var requested = await fixture.PostWithCsrfAsync(
            RequestEndpoint,
            csrf,
            CreateRequest(CreateEmail()));

        Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);

        var verification = ReadVerification(fixture);

        var attackerCsrf = await LoginAsync(
            fixture, attacker.Email!);

        using var response = await fixture.PostWithCsrfAsync(
            ConfirmEndpoint,
            attackerCsrf,
            new
            {
                UserId = owner.Id,
                RequestId = verification.RequestId.ToString(),
                verification.Token
            });

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        var storedOwner =
            await fixture.ReloadUserAsync(owner.Id);

        Assert.Equal(ownerEmail, storedOwner.Email);

        var storedAttacker =
            await fixture.ReloadUserAsync(attacker.Id);

        Assert.Equal(attackerEmail, storedAttacker.Email);

        var pending = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == verification.RequestId);

        Assert.Null(pending.ConsumedAt);

        Assert.False(await fixture.Db.AccountSecurityNotifications
            .AnyAsync(item =>
                item.EventId == verification.RequestId));
    }

    [Fact]
    public async Task ConsumedVerification_CannotBeReplayed()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-http-replay");

        var newEmail = CreateEmail();

        var csrf = await LoginAsync(fixture, user.Email!);

        using var requested = await fixture.PostWithCsrfAsync(
            RequestEndpoint,
            csrf,
            CreateRequest(newEmail));

        Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);

        var verification = ReadVerification(fixture);

        var body = new
        {
            RequestId = verification.RequestId.ToString(),
            verification.Token
        };

        using var confirmed = await fixture.PostWithCsrfAsync(
            ConfirmEndpoint, csrf, body);

        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);

        var newCsrf = await LoginAsync(fixture, newEmail);

        using var replay = await fixture.PostWithCsrfAsync(
            ConfirmEndpoint, newCsrf, body);

        Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);

        Assert.Equal(1, await fixture.Db.AccountSecurityNotifications
            .CountAsync(item =>
                item.EventId == verification.RequestId));

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(newEmail, stored.Email);

        using var me =
            await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public async Task InvalidToken_PreservesAccountAndSession()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-http-invalid-token");

        var originalEmail = user.Email;
        var originalStamp = user.SecurityStamp;

        var csrf = await LoginAsync(fixture, user.Email!);

        using var requested = await fixture.PostWithCsrfAsync(
            RequestEndpoint,
            csrf,
            CreateRequest(CreateEmail()));

        Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);

        var verification = ReadVerification(fixture);

        using var response = await fixture.PostWithCsrfAsync(
            ConfirmEndpoint,
            csrf,
            new
            {
                RequestId = verification.RequestId.ToString(),
                Token = "invalid-verification-token"
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalEmail, stored.Email);
        Assert.Equal(originalStamp, stored.SecurityStamp);

        var pending = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == verification.RequestId);

        Assert.Null(pending.ConsumedAt);

        Assert.False(await fixture.Db.AccountSecurityNotifications
            .AnyAsync(item =>
                item.EventId == verification.RequestId));

        using var me =
            await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }
}
