using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NexaFlow.API.Services.Mfa;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Mfa;

public sealed class AccountMfaEnrollmentTests
{
    [Fact]
    public async Task Enrollment_StoresOnlyProtectedAuthenticatorKey()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("mfa-enroll");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var result = await AccountMfaTestHelper.BeginAsync(
            fixture, user, session.Id);

        var stored = await fixture.Db.AccountMfaAuthenticators
            .AsNoTracking()
            .SingleAsync(item => item.UserId == user.Id);

        Assert.NotEqual(result.Key, stored.ProtectedKey);
        Assert.DoesNotContain(result.Key, stored.ProtectedKey);

        Assert.Equal(session.Id, stored.EnrollmentSessionId);
        Assert.Equal(user.SecurityStamp,
            stored.EnrollmentSecurityStamp);

        Assert.Null(stored.EnabledAt);
        Assert.Null(stored.LastAcceptedTimeStep);

        var account = await fixture.ReloadUserAsync(user.Id);

        Assert.False(account.TwoFactorEnabled);
    }

    [Fact]
    public async Task Enrollment_RejectsIncorrectPassword()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("mfa-wrong-password");

        var session = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        using var scope = fixture.CreateIndependentScope();

        var result = await scope.ServiceProvider
            .GetRequiredService<AccountMfaEnrollmentService>()
            .BeginAsync(
                user.Id,
                session.Id,
                user.SecurityStamp!,
                "incorrect-password",
                CancellationToken.None);

        Assert.Equal(
            AccountMfaOperationStatus.InvalidPassword,
            result.Status);

        Assert.Null(result.Value);

        Assert.False(await fixture.Db.AccountMfaAuthenticators
            .AnyAsync(item => item.UserId == user.Id));
    }

    [Fact]
    public async Task Confirmation_RejectsDifferentSession()
    {
        await using var fixture =
            new AuthenticationTestFixture(enableAccountMfa: true);

        await fixture.AssertDatabaseReadyAsync();

        var user = await fixture.CreateUserAsync("mfa-other-session");

        var first = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var second = await AccountMfaTestHelper
            .CreateSessionAsync(fixture, user);

        var enrollment = await AccountMfaTestHelper.BeginAsync(
            fixture, user, first.Id);

        using var scope = fixture.CreateIndependentScope();

        var result = await scope.ServiceProvider
            .GetRequiredService<
                AccountMfaEnrollmentConfirmationService>()
            .ConfirmAsync(
                user.Id,
                second.Id,
                user.SecurityStamp!,
                AccountMfaTestHelper.GenerateTotp(enrollment.Key),
                CancellationToken.None);

        Assert.Equal(
            AccountMfaOperationStatus.EnrollmentUnavailable,
            result.Status);

        Assert.False(
            (await fixture.ReloadUserAsync(user.Id))
                .TwoFactorEnabled);
    }
}
