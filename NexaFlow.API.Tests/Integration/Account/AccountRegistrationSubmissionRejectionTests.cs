using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;

namespace NexaFlow.API.Tests.Integration.Account;

[Collection("AccountRegistrationDeliveryQueue")]
public sealed class AccountRegistrationSubmissionRejectionTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task DisabledRegistration_DoesNotCreateAccount(
        bool registrationEnabled,
        bool deliveryEnabled)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        test.Settings.Enabled = registrationEnabled;
        test.DeliverySettings.Enabled = deliveryEnabled;

        Assert.Equal(
            AccountRegistrationSubmissionStatus.Unavailable,
            await test.CreateService()
                .SubmitAsync(test.CreateRequest()));

        Assert.False(await test.Db.Users
            .AnyAsync(item => item.Email == test.Email));
    }

    [Theory]
    [InlineData("email")]
    [InlineData("password")]
    [InlineData("confirmation")]
    [InlineData("workspace")]
    public async Task InvalidRegistration_DoesNotCreateAccount(
        string reason)
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        var request = test.CreateRequest();

        switch (reason)
        {
            case "email":
                request.Email = "invalid-email";
                break;

            case "password":
                request.Password = "weak";
                request.ConfirmPassword = request.Password;
                break;

            case "confirmation":
                request.ConfirmPassword = "different-password";
                break;

            case "workspace":
                request.WorkspaceName = "Invalid\nWorkspace";
                break;
        }

        Assert.Equal(
            AccountRegistrationSubmissionStatus.InvalidRequest,
            await test.CreateService().SubmitAsync(request));

        Assert.False(await test.Db.Users.AnyAsync(item =>
            item.Email == test.Email ||
            item.Email == request.Email));

        Assert.Null(test.Db.Database.CurrentTransaction);
        Assert.False(test.Db.ChangeTracker.HasChanges());
    }

    [Fact]
    public async Task CancelledSubmission_DoesNotCreateAccount()
    {
        await using var test =
            new AccountRegistrationSubmissionTestHelper();

        using var cancellation = new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            test.CreateService().SubmitAsync(
                test.CreateRequest(),
                cancellation.Token));

        Assert.False(await test.Db.Users
            .AnyAsync(item => item.Email == test.Email));
    }
}
