using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .AccountEmailChangeHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountEmailChangeConfirmationValidationHttpTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invalid-guid")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    public async Task InvalidRequestId_IsRejected(string? requestId)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-http-invalid-id");

        var csrf = await LoginAsync(fixture, user.Email!);

        using var response = await fixture.PostWithCsrfAsync(
            ConfirmEndpoint,
            csrf,
            new
            {
                RequestId = requestId,
                Token = "synthetic-token"
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        await AssertUnchangedAsync(fixture, user.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("invalid-token")]
    public async Task InvalidToken_IsRejected(string? token)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-http-token-validation");

        var originalStamp = user.SecurityStamp;
        var originalEmail = user.Email;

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
                Token = token
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var pending = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == verification.RequestId);

        Assert.Null(pending.ConsumedAt);
        Assert.Null(pending.CancelledAt);

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalStamp, stored.SecurityStamp);
        Assert.Equal(originalEmail, stored.Email);

        await AssertUnchangedAsync(fixture, user.Id);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OversizedInput_IsRejected(bool oversizedId)
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-http-confirmation-oversized");

        var csrf = await LoginAsync(fixture, user.Email!);

        using var response = await fixture.PostWithCsrfAsync(
            ConfirmEndpoint,
            csrf,
            new
            {
                RequestId = oversizedId
                    ? new string('a', 129)
                    : Guid.NewGuid().ToString(),

                Token = oversizedId
                    ? "synthetic-token"
                    : new string('a', 4097)
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        await AssertUnchangedAsync(fixture, user.Id);
    }

    private static async Task AssertUnchangedAsync(
        AuthenticationTestFixture fixture,
        string userId)
    {
        Assert.False(await fixture.Db.AccountSecurityNotifications
            .AnyAsync(item => item.UserId == userId));

        using var me =
            await fixture.Client.GetAsync("/api/auth/me");

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }
}
