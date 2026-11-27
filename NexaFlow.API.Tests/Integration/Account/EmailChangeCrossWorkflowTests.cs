using Microsoft.EntityFrameworkCore;
using NexaFlow.API.Services.Account;
using NexaFlow.API.Tests.Integration.Security;

namespace NexaFlow.API.Tests.Integration.Account;

public sealed class EmailChangeCrossWorkflowTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EmailChange_InvalidatesPasswordResetOnlyOnSuccess(
        bool successful)
    {
        await using var fixture = new AuthenticationTestFixture();

        var user = await fixture.CreateUserAsync(
            "email-cross-workflow");

        var email =
            await EmailChangeConfirmationTestHelper
                .CreateRequestAsync(fixture, user);

        var reset =
            await PasswordResetTransactionTestHelper
                .CreatePersistedRequestAsync(fixture, user);

        var service =
            EmailChangeConfirmationServiceTestHelper
                .CreateService(fixture);

        var result = await service.ConfirmAsync(
            user.Id,
            EmailChangeConfirmationServiceTestHelper
                .CreateConfirmation(
                    email.Request.Id,
                    successful
                        ? email.EncodedToken
                        : "YWJj"));

        Assert.Equal(
            successful,
            result.Status == EmailChangeConfirmationStatus.Success);

        var storedReset = await fixture.Db.PendingPasswordResets
            .AsNoTracking()
            .SingleAsync(item => item.Id == reset.Request.Id);

        var storedEmail = await fixture.Db.PendingEmailChanges
            .AsNoTracking()
            .SingleAsync(item => item.Id == email.Request.Id);

        Assert.Null(storedReset.ConsumedAt);
        Assert.Null(storedEmail.CancelledAt);

        if (successful)
        {
            Assert.NotNull(storedReset.CancelledAt);
            Assert.NotNull(storedEmail.ConsumedAt);

            Assert.NotEqual(
                reset.Request.ConcurrencyStamp,
                storedReset.ConcurrencyStamp);
        }
        else
        {
            Assert.Null(storedReset.CancelledAt);
            Assert.Null(storedEmail.ConsumedAt);

            Assert.Equal(
                reset.Request.ConcurrencyStamp,
                storedReset.ConcurrencyStamp);
        }
    }
}
