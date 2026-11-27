using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Tests.Integration.Security;

using static NexaFlow.API.Tests.Integration.Account
    .AccountPasswordTransactionTestHelper;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class AccountPasswordTransactionTests
{
    [Fact]
    public async Task SuccessfulChange_InvalidatesBothVerificationRequests()
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-transaction-success");

        var originalStamp = user.SecurityStamp;

        var (email, reset) =
            await AccountVerificationInvalidationTestHelper
                .CreateRequestsAsync(fixture, user);

        var result = await CreateService(fixture)
            .ChangePasswordAsync(user, CreateRequest());

        Assert.True(result.Succeeded);

        var storedEmail = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == email.Id);

        var storedReset = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == reset.Id);

        Assert.NotNull(storedEmail.CancelledAt);
        Assert.NotNull(storedReset.CancelledAt);

        Assert.Null(storedEmail.ConsumedAt);
        Assert.Null(storedReset.ConsumedAt);

        Assert.NotEqual(
            email.ConcurrencyStamp,
            storedEmail.ConcurrencyStamp);

        Assert.NotEqual(
            reset.ConcurrencyStamp,
            storedReset.ConcurrencyStamp);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.NotEqual(originalStamp, account.SecurityStamp);

        Assert.True(await fixture.Users.CheckPasswordAsync(
            account, NewPassword));

        Assert.False(await fixture.Users.CheckPasswordAsync(
            account, AuthenticationTestFixture.Password));
    }

    [Theory]
    [InlineData("wrong-password", "PasswordMismatch")]
    [InlineData("unchanged", "PasswordUnchanged")]
    [InlineData("invalid-policy", "PasswordRequiresUniqueChars")]
    public async Task FailedChange_PreservesVerificationRequests(
        string scenario,
        string expectedError)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "password-transaction-failure");

        var originalHash = user.PasswordHash;
        var originalStamp = user.SecurityStamp;

        var (email, reset) =
            await AccountVerificationInvalidationTestHelper
                .CreateRequestsAsync(fixture, user);

        var request = scenario switch
        {
            "wrong-password" => CreateRequest(
                currentPassword: "IncorrectPassword!2026"),

            "unchanged" => CreateRequest(
                newPassword: AuthenticationTestFixture.Password),

            "invalid-policy" => CreateRequest(
                newPassword: "aaaaaaaaaaaaaaaa"),

            _ => throw new ArgumentOutOfRangeException(
                nameof(scenario))
        };

        var result = await CreateService(fixture)
            .ChangePasswordAsync(user, request);

        Assert.False(result.Succeeded);

        Assert.Contains(
            result.Errors,
            error => error.Code == expectedError);

        var storedEmail = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == email.Id);

        var storedReset = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == reset.Id);

        Assert.Null(storedEmail.CancelledAt);
        Assert.Null(storedReset.CancelledAt);

        Assert.Equal(
            email.ConcurrencyStamp,
            storedEmail.ConcurrencyStamp);

        Assert.Equal(
            reset.ConcurrencyStamp,
            storedReset.ConcurrencyStamp);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.Equal(originalHash, account.PasswordHash);
        Assert.Equal(originalStamp, account.SecurityStamp);
    }
}
