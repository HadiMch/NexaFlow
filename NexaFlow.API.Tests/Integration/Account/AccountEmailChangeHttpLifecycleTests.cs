using System.Net;
using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .AccountEmailChangeHttpTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountEmailChangeHttpLifecycleTests
{
    [Fact]
    public async Task ReplacementRequest_InvalidatesPreviousVerification()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-http-replacement");

        var csrf = await LoginAsync(fixture, user.Email!);

        using var first = await fixture.PostWithCsrfAsync(
            RequestEndpoint,
            csrf,
            CreateRequest(CreateEmail()));

        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);

        var firstVerification = ReadVerification(fixture);

        fixture.EmailSender.Clear();

        var replacementEmail = CreateEmail();

        using var second = await fixture.PostWithCsrfAsync(
            RequestEndpoint,
            csrf,
            CreateRequest(replacementEmail));

        Assert.Equal(HttpStatusCode.Accepted, second.StatusCode);

        var secondVerification = ReadVerification(fixture);

        Assert.NotEqual(
            firstVerification.RequestId,
            secondVerification.RequestId);

        using var rejected = await fixture.PostWithCsrfAsync(
            ConfirmEndpoint,
            csrf,
            new
            {
                RequestId = firstVerification.RequestId.ToString(),
                firstVerification.Token
            });

        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);

        using var confirmed = await fixture.PostWithCsrfAsync(
            ConfirmEndpoint,
            csrf,
            new
            {
                RequestId = secondVerification.RequestId.ToString(),
                secondVerification.Token
            });

        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(replacementEmail, stored.Email);

        var previous = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == firstVerification.RequestId);

        Assert.NotNull(previous.CancelledAt);
        Assert.Null(previous.ConsumedAt);

        Assert.Equal(1, await fixture.Db.AccountSecurityNotifications
            .CountAsync(item => item.UserId == user.Id));
    }

    [Fact]
    public async Task RequestOverposting_CannotModifyProtectedFields()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-http-overposting");

        var other = await fixture.CreateUserAsync(
            "email-http-target");

        var originalEmail = user.Email;
        var otherEmail = other.Email;

        var csrf = await LoginAsync(fixture, user.Email!);

        var newEmail = CreateEmail();

        using var response = await fixture.PostWithCsrfAsync(
            RequestEndpoint,
            csrf,
            new
            {
                UserId = other.Id,
                Id = other.Id,
                NewEmail = newEmail,
                CurrentPassword =
                    AuthenticationTestFixture.Password,
                Email = "unauthorized@example.com",
                UserName = "unauthorized-user",
                IsActive = false,
                EmailConfirmed = false,
                Role = "Admin",
                Roles = new[] { "Admin" },
                SecurityStamp = "unauthorized-stamp",
                FirstName = "Unauthorized"
            });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        var pending = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.Equal(newEmail, pending.NewEmail);

        Assert.False(await fixture.Db.PendingEmailChanges
            .AnyAsync(item => item.UserId == other.Id));

        var stored = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalEmail, stored.Email);
        Assert.Equal(originalEmail, stored.UserName);
        Assert.True(stored.IsActive);
        Assert.True(stored.EmailConfirmed);
        Assert.Null(stored.FirstName);

        Assert.Empty(await fixture.Users.GetRolesAsync(stored));

        var storedOther = await fixture.ReloadUserAsync(other.Id);

        Assert.Equal(otherEmail, storedOther.Email);
    }
}
