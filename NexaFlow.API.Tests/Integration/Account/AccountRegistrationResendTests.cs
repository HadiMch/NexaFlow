using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Models;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationResendTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EligibleResend_ReplacesVerificationToken(
        bool expired)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var confirmation =
            await test.SubmitAndCreateConfirmationAsync();

        var original = await test.Db.PendingAccountRegistrations
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == confirmation.RequestId);

        var before = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == original.UserId);

        var now = expired
            ? original.ExpiresAt.AddSeconds(1)
            : original.CreatedAt.AddMinutes(
                test.Settings.ResendCooldownMinutes);

        var result = await test.CreateResend(now)
            .ResendAsync(new ResendRegistrationVerificationDto
            {
                Email = test.Email.ToUpperInvariant()
            });

        Assert.Equal(
            AccountRegistrationResendStatus.Accepted,
            result);

        var previous = await test.Db.PendingAccountRegistrations
            .AsNoTracking()
            .SingleAsync(item => item.Id == original.Id);

        Assert.Equal(now, previous.CancelledAt);
        Assert.Null(previous.ConsumedAt);

        var next = await test.Db.PendingAccountRegistrations
            .AsNoTracking()
            .SingleAsync(item =>
                item.UserId == original.UserId &&
                item.CancelledAt == null &&
                item.ConsumedAt == null);

        Assert.NotEqual(original.Id, next.Id);
        Assert.NotEqual(original.TokenHash, next.TokenHash);

        Assert.Equal(original.WorkspaceName, next.WorkspaceName);
        Assert.Equal(original.SecurityStamp, next.SecurityStamp);
        Assert.Equal(original.Email, next.Email);
        Assert.Equal(now, next.CreatedAt);

        var oldDelivery =
            await test.Db.AccountRegistrationDeliveries
                .AsNoTracking()
                .SingleAsync(item =>
                    item.RegistrationId == original.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Cancelled,
            oldDelivery.Status);

        Assert.Null(oldDelivery.ProtectedToken);
        Assert.Null(oldDelivery.LeaseId);

        var newDelivery =
            await test.Db.AccountRegistrationDeliveries
                .AsNoTracking()
                .SingleAsync(item =>
                    item.RegistrationId == next.Id);

        Assert.Equal(
            AccountRegistrationDeliveryStatus.Pending,
            newDelivery.Status);

        Assert.Equal(0, newDelivery.AttemptCount);

        Assert.True(test.Protector.TryUnprotect(
            next.Id,
            newDelivery.ProtectedToken,
            out var token));

        Assert.True(test.Tokens.MatchesToken(
            token, next.TokenHash));

        Assert.NotEqual(confirmation.Token, token);

        var after = await test.Db.Users
            .AsNoTracking()
            .SingleAsync(item => item.Id == before.Id);

        Assert.False(after.EmailConfirmed);
        Assert.Equal(before.PasswordHash, after.PasswordHash);
        Assert.Equal(before.SecurityStamp, after.SecurityStamp);

        Assert.False(await test.Db.WorkspaceMemberships
            .AnyAsync(item => item.UserId == before.Id));

        Assert.Equal(
            AccountRegistrationConfirmationStatus.InvalidVerification,
            await test.CreateConfirmation()
                .ConfirmAsync(confirmation));

        Assert.Null(test.Db.Database.CurrentTransaction);
    }

    [Fact]
    public async Task ResendDuringCooldown_DoesNotReplaceRequest()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var confirmation =
            await test.SubmitAndCreateConfirmationAsync();

        var original = await test.Db.PendingAccountRegistrations
            .AsNoTracking()
            .SingleAsync(item =>
                item.Id == confirmation.RequestId);

        var now = original.CreatedAt.AddMinutes(
            test.Settings.ResendCooldownMinutes)
            .AddSeconds(-1);

        Assert.Equal(
            AccountRegistrationResendStatus.Accepted,
            await test.CreateResend(now)
                .ResendAsync(
                    new ResendRegistrationVerificationDto
                    {
                        Email = test.Email
                    }));

        var stored = Assert.Single(
            await test.Db.PendingAccountRegistrations
                .AsNoTracking()
                .Where(item =>
                    item.UserId == original.UserId)
                .ToListAsync());

        Assert.Equal(original.Id, stored.Id);
        Assert.Equal(original.TokenHash, stored.TokenHash);
        Assert.Equal(original.ConcurrencyStamp,
            stored.ConcurrencyStamp);

        Assert.Null(stored.CancelledAt);

        Assert.Equal(1, await test.Db.AccountRegistrationDeliveries
            .CountAsync(item =>
                item.RegistrationId == original.Id));
    }
}
