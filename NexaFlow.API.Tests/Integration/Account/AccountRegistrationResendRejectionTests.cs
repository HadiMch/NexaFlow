using Microsoft.EntityFrameworkCore;
using NexaFlow.API.DTOs.Auth;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationResendRejectionTests
{
    [Fact]
    public async Task UnknownEmail_ReturnsGenericAcceptance()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var result = await test.CreateResend()
            .ResendAsync(new ResendRegistrationVerificationDto
            {
                Email = test.Email
            });

        Assert.Equal(
            AccountRegistrationResendStatus.Accepted,
            result);

        Assert.False(await test.Db.Users.AnyAsync(
            item => item.Email == test.Email));

        Assert.False(await test.Db.PendingAccountRegistrations
            .AnyAsync(item => item.Email == test.Email));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task DisabledResend_DoesNotModifyRegistration(
        bool registrationEnabled,
        bool deliveryEnabled)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var confirmation =
            await test.SubmitAndCreateConfirmationAsync();

        test.Settings.Enabled = registrationEnabled;
        test.DeliverySettings.Enabled = deliveryEnabled;

        Assert.Equal(
            AccountRegistrationResendStatus.Unavailable,
            await test.CreateResend(DateTime.UtcNow.AddHours(1))
                .ResendAsync(
                    new ResendRegistrationVerificationDto
                    {
                        Email = test.Email
                    }));

        var stored =
            await test.Db.PendingAccountRegistrations
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == confirmation.RequestId);

        Assert.Null(stored.CancelledAt);
        Assert.Null(stored.ConsumedAt);

        Assert.Equal(1,
            await test.Db.PendingAccountRegistrations
                .CountAsync(item =>
                    item.UserId == stored.UserId));
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid-email")]
    [InlineData("user @example.com")]
    [InlineData("user@example.com\r\nBcc: other@example.com")]
    public async Task InvalidEmail_IsRejected(string email)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        Assert.Equal(
            AccountRegistrationResendStatus.InvalidRequest,
            await test.CreateResend()
                .ResendAsync(
                    new ResendRegistrationVerificationDto
                    {
                        Email = email
                    }));

        Assert.Null(test.Db.Database.CurrentTransaction);
    }

    [Fact]
    public async Task CancelledOperation_DoesNotReplaceRequest()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var confirmation =
            await test.SubmitAndCreateConfirmationAsync();

        using var cancellation =
            new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            test.CreateResend(DateTime.UtcNow.AddHours(1))
                .ResendAsync(
                    new ResendRegistrationVerificationDto
                    {
                        Email = test.Email
                    },
                    cancellation.Token));

        var stored =
            await test.Db.PendingAccountRegistrations
                .AsNoTracking()
                .SingleAsync(item =>
                    item.Id == confirmation.RequestId);

        Assert.Null(stored.CancelledAt);

        Assert.Equal(1,
            await test.Db.PendingAccountRegistrations
                .CountAsync(item =>
                    item.UserId == stored.UserId));
    }
}
