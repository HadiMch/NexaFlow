using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Account;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeRequestSuccessTests
{
    [Fact]
    public async Task ValidRequest_CreatesPendingEmailChange()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-change-valid");

        var newEmail = CreateEmail();

        var result = await fixture.EmailChangeRequests
            .RequestAsync(user, CreateRequest(newEmail));

        Assert.True(result.Succeeded);

        Assert.Equal(
            EmailChangeRequestStatus.Success,
            result.Status);

        var pending = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(request => request.UserId == user.Id);

        Assert.Equal(user.Email, pending.OriginalEmail);
        Assert.Equal(newEmail, pending.NewEmail);

        Assert.Equal(
            fixture.Users.NormalizeEmail(newEmail),
            pending.NormalizedNewEmail);

        Assert.Null(pending.ConsumedAt);
        Assert.Null(pending.CancelledAt);

        Assert.Equal(64, pending.TokenHash.Length);
    }

    [Fact]
    public async Task ValidRequest_SendsExactlyOneVerificationEmail()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-change-delivery");

        var newEmail = CreateEmail();

        var result = await fixture.EmailChangeRequests
            .RequestAsync(user, CreateRequest(newEmail));

        Assert.True(result.Succeeded);

        var message = Assert.Single(
            fixture.EmailSender.Messages);

        Assert.Equal(newEmail, message.ToAddress);

        Assert.Equal(
            "NexaFlow - Confirm your new email address",
            message.Subject);

        Assert.Contains(
            "/account/confirm-email-change#",
            message.TextBody);

        Assert.False(
            string.IsNullOrWhiteSpace(message.HtmlBody));
    }

    [Fact]
    public async Task ValidRequest_DoesNotModifyAccountIdentity()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-change-identity");

        var originalEmail = user.Email;
        var originalNormalizedEmail = user.NormalizedEmail;
        var originalUserName = user.UserName;
        var originalNormalizedUserName = user.NormalizedUserName;
        var originalSecurityStamp = user.SecurityStamp;

        var result = await fixture.EmailChangeRequests
            .RequestAsync(user, CreateRequest(CreateEmail()));

        Assert.True(result.Succeeded);

        var storedUser =
            await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalEmail, storedUser.Email);

        Assert.Equal(
            originalNormalizedEmail,
            storedUser.NormalizedEmail);

        Assert.Equal(
            originalUserName,
            storedUser.UserName);

        Assert.Equal(
            originalNormalizedUserName,
            storedUser.NormalizedUserName);

        Assert.Equal(
            originalSecurityStamp,
            storedUser.SecurityStamp);

        Assert.True(storedUser.EmailConfirmed);
    }

    [Fact]
    public async Task ValidRequest_UsesConfiguredExpiration()
    {
        await using var fixture =
            new AuthenticationTestFixture();

        var user =
            await fixture.CreateUserAsync("email-change-expiry");

        var before = DateTime.UtcNow;

        var result = await fixture.EmailChangeRequests
            .RequestAsync(user, CreateRequest(CreateEmail()));

        var after = DateTime.UtcNow;

        Assert.True(result.Succeeded);
        Assert.NotNull(result.ExpiresAt);

        var pending = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(request => request.UserId == user.Id);

        Assert.InRange(
            pending.CreatedAt,
            before,
            after);

        Assert.Equal(
            TimeSpan.FromMinutes(30),
            pending.ExpiresAt - pending.CreatedAt);

        Assert.NotNull(result.ExpiresAt);

        Assert.InRange(
            result.ExpiresAt.Value - pending.ExpiresAt,
            TimeSpan.Zero,
            TimeSpan.FromTicks(9));
    }

    private static string CreateEmail()
    {
        return $"replacement-{Guid.NewGuid():N}@example.com";
    }

    private static RequestEmailChangeDto CreateRequest(
        string email)
    {
        return new RequestEmailChangeDto
        {
            NewEmail = email,
            CurrentPassword =
                AuthenticationTestFixture.Password
        };
    }
}